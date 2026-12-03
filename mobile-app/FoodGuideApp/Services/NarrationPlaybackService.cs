using System.Diagnostics;

namespace FoodGuideApp.Services;

public enum NarrationStatus { Completed, Stopped, Unavailable, Failed }

public readonly record struct NarrationResult(NarrationStatus Status, TimeSpan Played);

public sealed class NarrationPlaybackService(IAudioFocusService audioFocus)
{
    private static readonly HttpClient http = new();
    private readonly SemaphoreSlim playbackGate = new(1);

    public async Task<NarrationResult> PlayAsync(int poiId, string language, string text,
        Action<TimeSpan?> started, Action<TimeSpan>? progress, CancellationToken cancellationToken,
        Func<bool>? isStillRelevant = null)
    {
        try
        {
            await playbackGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return new(NarrationStatus.Stopped, TimeSpan.Zero);
        }

        var mp3Played = TimeSpan.Zero;
        using var playback = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = playback.Token;
        string? path = null;
        var hasFocus = false;
        try
        {
            if (poiId > 0)
            {
                path = Path.Combine(FileSystem.CacheDirectory, $"narration-{Guid.NewGuid():N}.mp3");
                if (!await TryDownloadAsync(poiId, language, path, token).ConfigureAwait(false))
                {
                    DeleteAudio(path);
                    path = null;
                }
            }

            token.ThrowIfCancellationRequested();
            if (isStillRelevant?.Invoke() == false)
                return new(NarrationStatus.Stopped, TimeSpan.Zero);
            if (path is null && string.IsNullOrWhiteSpace(text))
                return new(NarrationStatus.Unavailable, TimeSpan.Zero);

            audioFocus.FocusLost += OnFocusLost;
            hasFocus = await MainThread.InvokeOnMainThreadAsync(audioFocus.RequestFocus).ConfigureAwait(false);
            if (!hasFocus)
                return new(NarrationStatus.Failed, TimeSpan.Zero);

            if (path is not null)
            {
                try
                {
                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        token.ThrowIfCancellationRequested();
                        using var player = new Mp3Player(path);
                        await player.Ready.WaitAsync(TimeSpan.FromSeconds(3), token);
                        var duration = player.Duration;
                        if (duration <= TimeSpan.Zero)
                            throw new InvalidOperationException("Narration audio has no duration.");

                        token.ThrowIfCancellationRequested();
                        player.Play();
                        started(duration);
                        try
                        {
                            while (!player.Finished.IsCompleted)
                            {
                                token.ThrowIfCancellationRequested();
                                mp3Played = player.Position;
                                progress?.Invoke(mp3Played);
                                await Task.WhenAny(player.Finished, Task.Delay(250, token));
                            }
                            await player.Finished;
                            mp3Played = duration;
                        }
                        finally
                        {
                            if (token.IsCancellationRequested && !player.Finished.IsCompleted)
                                mp3Played = player.Position;
                        }
                    }).ConfigureAwait(false);
                    Debug.WriteLine($"[AUDIO] MP3 completed | {poiId} | {language}");
                    return new(NarrationStatus.Completed, mp3Played);
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    Debug.WriteLine($"[AUDIO] MP3 playback failed: {ex.Message}");
                }
            }

            token.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(text))
                return new(NarrationStatus.Failed, mp3Played);

            var locales = await TextToSpeech.Default.GetLocalesAsync().WaitAsync(token).ConfigureAwait(false);
            var lang = language.Split('-')[0];
            var locale = locales.FirstOrDefault(l => l.Language.StartsWith(language, StringComparison.OrdinalIgnoreCase))
                ?? locales.FirstOrDefault(l => l.Language.StartsWith(lang, StringComparison.OrdinalIgnoreCase))
                ?? locales.FirstOrDefault(l => l.Language.StartsWith("vi", StringComparison.OrdinalIgnoreCase))
                ?? locales.FirstOrDefault();
            token.ThrowIfCancellationRequested();
            started(null);
            var timer = Stopwatch.StartNew();
            try
            {
                await TextToSpeech.Default.SpeakAsync(text,
                    new SpeechOptions { Locale = locale, Pitch = 1, Volume = 1 }, token)
                    .ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                if (SpeechGuard.CompletedTooFast(text, timer.Elapsed))
                    return new(NarrationStatus.Failed, mp3Played);
                return new(NarrationStatus.Completed, mp3Played + timer.Elapsed);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return new(NarrationStatus.Stopped, mp3Played + timer.Elapsed);
            }
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
            return new(NarrationStatus.Stopped, mp3Played);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AUDIO] Narration failed: {ex.Message}");
            return new(NarrationStatus.Failed, mp3Played);
        }
        finally
        {
            audioFocus.FocusLost -= OnFocusLost;
            try
            {
                if (hasFocus)
                    await MainThread.InvokeOnMainThreadAsync(audioFocus.AbandonFocus).ConfigureAwait(false);
            }
            finally
            {
                if (path is not null)
                    DeleteAudio(path);
                playbackGate.Release();
            }
        }

        void OnFocusLost()
        {
            try { playback.Cancel(); }
            catch (ObjectDisposedException) { }
        }
    }

    private static async Task<bool> TryDownloadAsync(int poiId, string language, string path, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            var lang = Uri.EscapeDataString(language.Trim().ToLowerInvariant());
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{AppConfig.BaseUrl}/api/Audio/{poiId}/{lang}");
            request.Headers.Add("ngrok-skip-browser-warning", "true");
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "audio/mpeg")
                return false;

            await using var file = File.Create(path);
            await response.Content.CopyToAsync(file, timeout.Token).ConfigureAwait(false);
            return file.Length > 0;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            token.ThrowIfCancellationRequested();
            Debug.WriteLine($"[AUDIO] MP3 download unavailable: {ex.Message}");
            return false;
        }
    }

    private static void DeleteAudio(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"[AUDIO] Could not remove temporary MP3: {ex.Message}");
        }
    }
}
