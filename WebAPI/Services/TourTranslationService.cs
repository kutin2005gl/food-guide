using Microsoft.EntityFrameworkCore;
using WebAPI.Data;
using WebAPI.Models.Entities;

namespace WebAPI.Services;

public sealed class TourTranslationService(
    AppDbContext db, TranslateService translator, ILogger<TourTranslationService> logger)
{
    public static string NormalizeLanguage(string? language) => language?.Trim().ToLowerInvariant() ?? "";

    public async Task<string[]> GetTargetLanguagesAsync(CancellationToken cancellationToken)
    {
        var codes = await db.SupportedLanguages.Select(language => language.Code).ToListAsync(cancellationToken);
        return codes.Select(NormalizeLanguage).Where(code => code is not ("" or "vi")).Distinct().ToArray();
    }

    public async Task RefreshAsync(Tour source, IReadOnlyCollection<string> languages,
        bool refreshName, bool refreshDescription, CancellationToken cancellationToken)
    {
        if (languages.Count == 0)
            return;

        var translations = db.TourTranslations.Where(t => t.TourId == source.Id && languages.Contains(t.Language));
        var before = await translations.AsNoTracking().ToDictionaryAsync(t => t.Language, cancellationToken);
        var candidates = await Task.WhenAll(languages.Select(async language =>
        {
            before.TryGetValue(language, out var previous);
            var name = refreshName || string.IsNullOrWhiteSpace(previous?.Name)
                ? TranslateFieldAsync(source.Name, language, cancellationToken)
                : Task.FromResult<string?>(null);
            var description = refreshDescription || string.IsNullOrWhiteSpace(previous?.Description)
                ? TranslateFieldAsync(source.Description, language, cancellationToken)
                : Task.FromResult<string?>(null);
            var translated = await Task.WhenAll(name, description);
            return (Language: language, Name: translated[0], Description: translated[1]);
        }));

        if (candidates.All(candidate => candidate.Name is null && candidate.Description is null))
            return;

        // Make the comparison and write atomic. A newer source or manual translation wins.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await db.Tours.AnyAsync(t => t.Id == source.Id && t.IsActive &&
            t.Name == source.Name && t.Description == source.Description, cancellationToken))
            return;

        var current = await translations.ToDictionaryAsync(t => t.Language, cancellationToken);
        foreach (var candidate in candidates)
        {
            if (candidate.Name is null && candidate.Description is null)
                continue;

            before.TryGetValue(candidate.Language, out var previous);
            current.TryGetValue(candidate.Language, out var saved);
            if (saved?.Name != previous?.Name || saved?.Description != previous?.Description)
                continue;

            if (saved is null)
            {
                saved = new TourTranslation { TourId = source.Id, Language = candidate.Language };
                db.TourTranslations.Add(saved);
            }

            saved.Name = candidate.Name ?? saved.Name;
            saved.Description = candidate.Description ?? saved.Description;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<string?> TranslateFieldAsync(string text, string language, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (translated, succeeded) = await translator.TranslateAsync(text, "vi", language)
                .WaitAsync(TimeSpan.FromSeconds(4), cancellationToken);
            return succeeded && !string.IsNullOrWhiteSpace(translated) ? translated.Trim() : null;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Tour translation failed for {LanguageCode}", language);
            return null;
        }
    }
}

// Anonymous tour requests must not call the translator on every hit while it is down:
// at most one backfill attempt per tour and language every 10 minutes.
public sealed class TourBackfillThrottle(TimeProvider clock)
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(10);
    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int TourId, string Language), DateTimeOffset> _attempts = new();

    public bool TryStart(int tourId, string language)
    {
        var now = clock.GetUtcNow();
        var key = (tourId, language);
        while (true)
        {
            if (!_attempts.TryGetValue(key, out var last))
            {
                if (_attempts.TryAdd(key, now)) return true;
                continue;
            }
            if (now - last < RetryDelay) return false;
            if (_attempts.TryUpdate(key, now, last)) return true;
        }
    }
}
