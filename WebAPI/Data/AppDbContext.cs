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
    public DbSet<SupportedLanguage> SupportedLanguages => Set<SupportedLanguage>();
    public DbSet<AnalyticsEvent> AnalyticsEvents => Set<AnalyticsEvent>();
    public DbSet<AppUsageEvent> AppUsageEvents => Set<AppUsageEvent>();
}
