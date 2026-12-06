namespace WebAPI.Services.Interfaces;

public interface IAudioCacheService
{
    int PendingCount { get; }

    Task<CachedAudio?> GetOrCreateAsync(string text, string language, CancellationToken cancellationToken);

    /// <summary>Read-only: checks the cache file only. Never generates audio and never calls the provider.</summary>
    AudioCacheState GetState(string text, string language);
}

public enum AudioCacheState { Cached, NotCached, NotConfigured, TooLong }

public sealed record CachedAudio(string Key, string FilePath);
