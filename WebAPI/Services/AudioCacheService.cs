using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.RateLimiting;
using WebAPI.Services.Interfaces;

namespace WebAPI.Services;

public sealed class AudioCacheService(
    ITtsProvider provider,
    IConfiguration configuration,
    IWebHostEnvironment environment,
    IHostApplicationLifetime lifetime,
    ILogger<AudioCacheService> logger) : IAudioCacheService, IDisposable
{
    internal const int MaxNarrationCharacters = 5_000;
    private const int MaxPendingGenerations = 16;
    private readonly string _cacheDirectory = Path.Combine(environment.WebRootPath, "audio", "tts-cache");
    private readonly ConcurrentDictionary<string, Lazy<Task<CachedAudio?>>> _pending = new();
    private readonly SemaphoreSlim _generationSlots = new(MaxPendingGenerations, MaxPendingGenerations);
    private readonly SemaphoreSlim _providerSlot = new(1, 1);
    private readonly FixedWindowRateLimiter _providerBudget = new(new FixedWindowRateLimiterOptions
    {
        PermitLimit = configuration.GetValue("AzureTts:MaxRequestsPerHour", 120),
        Window = TimeSpan.FromHours(1),
        AutoReplenishment = false,
        QueueLimit = 0
    });

    public int PendingCount => _pending.Count;

    public void Dispose() => _providerBudget.Dispose();

    public Task<CachedAudio?> GetOrCreateAsync(string text, string language, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (Plan(text, language) is not var (audio, locale, voice))
            return Task.FromResult<CachedAudio?>(null);

        if (File.Exists(audio.FilePath))
            return Task.FromResult<CachedAudio?>(audio);

        var request = _pending.GetOrAdd(audio.Key,
            _ => new Lazy<Task<CachedAudio?>>(() => GenerateAsync(audio, text, locale, voice)));

        // Cancel this wait independently of the shared generation.
        return request.Value.WaitAsync(cancellationToken);
    }

    public AudioCacheState GetState(string text, string language)
    {
        if (!provider.IsConfigured || ResolveVoice(language) is null)
            return AudioCacheState.NotConfigured;
        if (text.Length > MaxNarrationCharacters)
            return AudioCacheState.TooLong;

        return Plan(text, language) is { } plan && File.Exists(plan.Audio.FilePath)
            ? AudioCacheState.Cached
            : AudioCacheState.NotCached;
    }

    private string? ResolveVoice(string language)
    {
        language = language.Trim().ToLowerInvariant();
        var voice = configuration[$"AzureTts:Voices:{language}"]?.Trim();
        if (!string.IsNullOrEmpty(voice))
            return voice;

        return language switch
        {
            "vi" => "vi-VN-HoaiMyNeural",
            "en" => "en-US-JennyNeural",
            "zh" => "zh-CN-XiaoxiaoNeural",
            "ko" => "ko-KR-SunHiNeural",
            "ja" => "ja-JP-NanamiNeural",
            "fr" => "fr-FR-DeniseNeural",
            _ => null
        };
    }

    // Shared by GetOrCreateAsync and GetState so both compute the same cache key. Null = cannot synthesize.
    private (CachedAudio Audio, string Locale, string Voice)? Plan(string text, string language)
    {
        var voice = ResolveVoice(language);
        if (!provider.IsConfigured || voice is null || text.Length > MaxNarrationCharacters)
            return null;

        var localeEnd = voice.LastIndexOf('-');
        var locale = localeEnd > 0 ? voice[..localeEnd] : language.Trim().ToLowerInvariant();
        var key = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new[] { locale, voice, text })));
        // The default static file provider excludes dot-prefixed files.
        return (new CachedAudio(key, Path.Combine(_cacheDirectory, $".{key}.mp3")), locale, voice);
    }

    private async Task<CachedAudio?> GenerateAsync(CachedAudio audio, string text, string locale, string voice)
    {
        if (!_generationSlots.Wait(0))
        {
            _pending.TryRemove(audio.Key, out _);
            return null;
        }

        var stopping = lifetime.ApplicationStopping;
        try
        {
            // A previous generation may have published the file before this job entered the dictionary.
            if (File.Exists(audio.FilePath))
                return audio;

            await _providerSlot.WaitAsync(stopping);
            byte[]? bytes;
            try
            {
                _providerBudget.TryReplenish();
                using var permit = _providerBudget.AttemptAcquire();
                if (!permit.IsAcquired)
                    return null;

                bytes = await provider.SynthesizeAsync(text, locale, voice, stopping);
            }
            finally
            {
                _providerSlot.Release();
            }

            if (bytes is not { Length: > 0 })
                return null;

            Directory.CreateDirectory(_cacheDirectory);
            var tempPath = Path.Combine(_cacheDirectory, $".{Guid.NewGuid():N}.tmp");
            try
            {
                await File.WriteAllBytesAsync(tempPath, bytes, stopping);
                if (OperatingSystem.IsWindows())
                    File.SetAttributes(tempPath, FileAttributes.Hidden);
                stopping.ThrowIfCancellationRequested();
                File.Move(tempPath, audio.FilePath);
            }
            catch (IOException) when (File.Exists(audio.FilePath))
            {
                // Another process published the same content.
            }
            finally
            {
                File.Delete(tempPath);
            }

            return audio;
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("Could not cache generated audio ({ErrorType}).", ex.GetType().Name);
            return null;
        }
        finally
        {
            _pending.TryRemove(audio.Key, out _);
            _generationSlots.Release();
        }
    }
}
