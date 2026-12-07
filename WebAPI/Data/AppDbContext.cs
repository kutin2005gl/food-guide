using Microsoft.EntityFrameworkCore;
using WebAPI.Models.Entities;

namespace WebAPI.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Poi> Pois => Set<Poi>();
    public DbSet<Translation> Translations => Set<Translation>();
    public DbSet<AudioFile> AudioFiles => Set<AudioFile>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<Tour> Tours => Set<Tour>();
    public DbSet<TourPoi> TourPois => Set<TourPoi>();
    public DbSet<TourTranslation> TourTranslations => Set<TourTranslation>();
    public DbSet<SupportedLanguage> SupportedLanguages => Set<SupportedLanguage>();
    public DbSet<AnalyticsEvent> AnalyticsEvents => Set<AnalyticsEvent>();
    public DbSet<AppUsageEvent> AppUsageEvents => Set<AppUsageEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var pois = modelBuilder.Entity<Poi>();
        pois.Property(p => p.IsVerified).HasDefaultValue(true);
        pois.HasIndex(p => p.ExternalKey).IsUnique().HasFilter("\"ExternalKey\" IS NOT NULL");
        pois.HasOne(p => p.ParentPoi).WithMany(p => p.Children)
            .HasForeignKey(p => p.ParentPoiId).OnDelete(DeleteBehavior.Restrict);
    }

    internal Task<bool> IsUnverifiedPoiAsync(int id, CancellationToken cancellationToken = default) =>
        Pois.AnyAsync(p => p.Id == id && !p.IsVerified, cancellationToken);

    // Check and insert in one SQLite statement so a concurrent edit keeps its text.
    internal Task<int> InsertTranslationIfMissingAsync(int poiId, string language, string text) =>
        Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "Translations" ("PoiId", "Language", "Text")
            SELECT {poiId}, {language}, {text}
            WHERE NOT EXISTS (
                SELECT 1 FROM "Translations" WHERE "PoiId" = {poiId} AND "Language" = {language}
            )
            """);
}
