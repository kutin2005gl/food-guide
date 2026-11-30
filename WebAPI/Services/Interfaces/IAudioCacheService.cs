namespace WebAPI.Services.Interfaces;

public interface IAudioCacheService
{
    int PendingCount { get; }

    Task<CachedAudio?> GetOrCreateAsync(string text, string language, CancellationToken cancellationToken);
}

public sealed record CachedAudio(string Key, string FilePath);
