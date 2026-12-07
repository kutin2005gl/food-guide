using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebAPI.Data;
using WebAPI.Models.Entities;
using Xunit;
using Xunit.Abstractions;
using Updater = UpdateRealDb.Program;

namespace WebAPI.Tests;

public sealed class VinhKhanhSeedTests(ITestOutputHelper output)
{
    private const string TourName = "Food Tour Vĩnh Khánh – Từ đầu phố đến cuối phố";
    private static readonly string[] TourOrder =
        ["Quán Ốc Vũ", "Chilli - Lẩu Nướng Tự Chọn", "Ốc Đào II", "Quán Ốc Thảo", "Quán Hỏa", "Ốc Oanh", "Ớt Xiêm Quán"];

    [Fact]
    public async Task NewApiDatabaseHasSevenDistrictFourPoisWithEveryLanguageAndOneWalkingTour()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await using var db = factory.OpenDatabaseContext();

        var pois = await db.Pois.Include(poi => poi.Translations).Where(poi => poi.ParentPoiId != null).ToListAsync();
        Assert.Equal(TourOrder.Order(), pois.Select(poi => poi.Name).Order());
        var languageCodes = (await db.SupportedLanguages.Select(language => language.Code).ToListAsync()).Order();
        Assert.All(pois, poi =>
        {
            Assert.True(poi.IsActive);
            Assert.Contains("Vĩnh Khánh", poi.Description);
            Assert.InRange(poi.Latitude, 10.75, 10.77);
            Assert.InRange(poi.Longitude, 106.69, 106.71);
            Assert.Equal(25, poi.RadiusMeters);
            Assert.Equal(languageCodes, poi.Translations.Select(translation => translation.Language).Order());
            Assert.All(poi.Translations, translation => Assert.False(string.IsNullOrWhiteSpace(translation.Text)));
        });

        var tour = Assert.Single(await db.Tours.Include(item => item.TourPois).ThenInclude(stop => stop.Poi).ToListAsync());
        Assert.True(tour.IsActive);
        Assert.Equal(TourName, tour.Name);
        Assert.Equal(TourOrder, tour.TourPois.OrderBy(stop => stop.Order).Select(stop => stop.Poi!.Name));
        Assert.Equal(Enumerable.Range(1, 7), tour.TourPois.Select(stop => stop.Order).Order());
    }

    [Fact]
    public async Task NewApiDatabaseHasTheFoodStreetAreaWithTheSevenShopsInItsProvince()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await using var db = factory.OpenDatabaseContext();

        var pois = await db.Pois.Include(poi => poi.Translations).ToListAsync();
        Assert.Equal(8, pois.Count);
        var area = Assert.Single(pois, poi => poi.ParentPoiId == null);
        Assert.Equal("Phố ẩm thực Vĩnh Khánh", area.Name);
        Assert.Equal("Thành phố Hồ Chí Minh", area.Province);
        Assert.Equal("pho_am_thuc", area.Category);
        Assert.True(area.IsActive);
        Assert.True(area.IsVerified);
        Assert.False(string.IsNullOrWhiteSpace(area.Description));
        Assert.Equal(80, area.RadiusMeters);
        var languageCodes = (await db.SupportedLanguages.Select(language => language.Code).ToListAsync()).Order();
        Assert.Equal(languageCodes, area.Translations.Select(translation => translation.Language).Order());
        Assert.All(area.Translations, translation => Assert.False(string.IsNullOrWhiteSpace(translation.Text)));

        var shops = pois.Where(poi => poi.ParentPoiId == area.Id).ToList();
        Assert.Equal(TourOrder.Order(), shops.Select(shop => shop.Name).Order());
        Assert.All(shops, shop => Assert.Equal(area.Province, shop.Province));
        Assert.Equal(shops.Average(shop => shop.Latitude), area.Latitude, 5);
        Assert.Equal(shops.Average(shop => shop.Longitude), area.Longitude, 5);
        Assert.DoesNotContain(await db.TourPois.ToListAsync(), stop => stop.PoiId == area.Id);
    }

    [Fact]
    public async Task SeededGeofencesDoNotOverlap()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await using var db = factory.OpenDatabaseContext();

        // The area geofence contains shops by design, so only the shops are compared.
        var pois = (await db.Pois.Where(poi => poi.ParentPoiId != null).ToListAsync()).OrderBy(poi => Array.IndexOf(TourOrder, poi.Name)).ToArray();
        Assert.Equal(7, pois.Length);
        for (var first = 0; first < pois.Length; first++)
        {
            for (var second = first + 1; second < pois.Length; second++)
            {
                var (a, b) = (pois[first], pois[second]);
                var distance = DistanceMeters(a, b);
                if (second == first + 1)
                    output.WriteLine($"{a.Name} -> {b.Name}: {distance:F1} m, radii {a.RadiusMeters} + {b.RadiusMeters}");
                Assert.True(a.RadiusMeters + b.RadiusMeters < distance,
                    $"{a.Name} and {b.Name} overlap: {distance:F1} m apart, radii {a.RadiusMeters} + {b.RadiusMeters}");
            }
        }
    }

    // Haversine distance on a spherical Earth.
    private static double DistanceMeters(Poi a, Poi b)
    {
        static double Radians(double degrees) => degrees * Math.PI / 180;
        var h = Math.Pow(Math.Sin(Radians(b.Latitude - a.Latitude) / 2), 2) +
            Math.Cos(Radians(a.Latitude)) * Math.Cos(Radians(b.Latitude)) *
            Math.Pow(Math.Sin(Radians(b.Longitude - a.Longitude) / 2), 2);
        return 2 * 6_371_000 * Math.Asin(Math.Sqrt(h));
    }

    [Fact]
    public async Task ExistingApiDatabaseKeepsOldPoisWhenMigratedOnStartup()
    {
        await using var factory = new ApiFactory();
        await using (var before = factory.OpenDatabaseContext())
            await before.GetService<IMigrator>().MigrateAsync("20261130000000_RemoveModelManagedAdmin");

        using var client = factory.CreateClient();
        await using var after = factory.OpenDatabaseContext();
        Assert.Equal(3, await after.Pois.CountAsync());
        Assert.Equal("Quán Phở Bà Dậu", (await after.Pois.FindAsync(1))!.Name);
        Assert.Empty(await after.Tours.ToListAsync());
        Assert.Empty(await after.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public void UpdaterPreviewsAndAppliesTwiceOnACopyWithBackupsAndNoDuplicateRows()
    {
        using var files = new TestDatabases();
        var sourcePath = Path.Combine(files.Directory.FullName, "original.db");
        var copyPath = Path.Combine(files.Directory.FullName, "update copy.db");
        int matchedId;
        int legacyTourId;
        int matchedTranslationId;
        var legacyDate = new DateTime(2024, 5, 1);
        using (var source = OpenContext(sourcePath, SqliteOpenMode.ReadWriteCreate))
        {
            source.Database.Migrate();
            var matched = new Poi
            {
                Name = TourOrder[0],
                IsActive = false,
                ImagePath = "/existing.jpg",
                CreatedAt = legacyDate,
                Translations = [new Translation { Language = "vi", Text = "Lời cũ" }]
            };
            var legacyTour = new Tour { Name = "Tour cũ", TourPois = [new TourPoi { PoiId = 1, Order = 1 }] };
            var matchingTour = new Tour
            {
                Name = TourName,
                TourPois = [new TourPoi { PoiId = 2, Order = 1 }, new TourPoi { Poi = matched, Order = 2 }]
            };
            source.AddRange(matched, legacyTour, matchingTour);
            source.SaveChanges();
            matchedId = matched.Id;
            legacyTourId = legacyTour.Id;
            matchedTranslationId = Assert.Single(matched.Translations).Id;
        }
        File.Copy(sourcePath, copyPath);

        // Keep a committed write in the WAL while the updater takes its first backup.
        using var writer = new SqliteConnection(ConnectionString(copyPath, SqliteOpenMode.ReadWrite));
        writer.Open();
        using (var command = writer.CreateCommand())
        {
            command.CommandText = """
                PRAGMA journal_mode = WAL;
                PRAGMA wal_autocheckpoint = 0;
                UPDATE Pois SET Description = 'Committed in WAL' WHERE Id = 1;
                """;
            command.ExecuteNonQuery();
        }

        Assert.Equal(0, Updater.Main(["--db", copyPath]));
        Assert.Equal(0, Updater.Main(["--db", copyPath, "--dry-run"]));
        Assert.Empty(files.Directory.GetFiles("*.backup-*.db"));
        using (var previewed = OpenContext(copyPath))
        {
            Assert.Equal(4, previewed.Pois.Count());
            Assert.Equal("Lời cũ", previewed.Translations.Find(matchedTranslationId)!.Text);
        }

        Assert.Equal(0, Updater.Main(["--db", copyPath, "--apply"]));
        var firstBackupPath = Assert.Single(files.Directory.GetFiles("*.backup-*.db")).FullName;
        using (var backup = OpenContext(firstBackupPath))
        {
            Assert.Equal(4, backup.Pois.Count());
            Assert.Equal("Committed in WAL", backup.Pois.Find(1)!.Description);
            Assert.Equal("Lời cũ", backup.Translations.Find(matchedTranslationId)!.Text);
        }

        Assert.Equal(0, Updater.Main(["--db", copyPath, "--apply"]));
        var secondBackup = Assert.Single(files.Directory.GetFiles("*.backup-*.db"), file => file.FullName != firstBackupPath);
        using var beforeRerun = OpenContext(secondBackup.FullName);
        using var updated = OpenContext(copyPath);
        Assert.Equal(10, updated.Pois.Count());
        Assert.Equal(48, updated.Translations.Count());
        Assert.Equal(2, updated.Tours.Count());
        Assert.Equal(9, updated.TourPois.Count());
        Assert.Equal(beforeRerun.Pois.OrderBy(poi => poi.Id).Select(poi => poi.Id).ToArray(),
            updated.Pois.OrderBy(poi => poi.Id).Select(poi => poi.Id).ToArray());
        Assert.Equal(beforeRerun.Translations.OrderBy(item => item.Id).Select(item => item.Id).ToArray(),
            updated.Translations.OrderBy(item => item.Id).Select(item => item.Id).ToArray());
        Assert.Equal(beforeRerun.TourPois.OrderBy(stop => stop.Id).Select(stop => stop.Id).ToArray(),
            updated.TourPois.OrderBy(stop => stop.Id).Select(stop => stop.Id).ToArray());

        var preservedPoi = updated.Pois.Find(matchedId)!;
        Assert.False(preservedPoi.IsActive);
        Assert.Equal("/existing.jpg", preservedPoi.ImagePath);
        Assert.Equal(legacyDate, preservedPoi.CreatedAt);
        Assert.StartsWith("Nếu bạn bắt đầu", updated.Translations.Find(matchedTranslationId)!.Text);
        Assert.Equal("Committed in WAL", updated.Pois.Find(1)!.Description);
        Assert.Equal(1, updated.TourPois.Single(stop => stop.TourId == legacyTourId).PoiId);
        var matchingTourId = updated.Tours.Single(tour => tour.Name == TourName).Id;
        Assert.Equal(TourOrder.Append("Bánh Mì Hùng"), updated.TourPois.Where(stop => stop.TourId == matchingTourId)
            .OrderBy(stop => stop.Order).Select(stop => stop.Poi!.Name).ToArray());

        using var original = OpenContext(sourcePath);
        Assert.Equal(4, original.Pois.Count());
        Assert.Equal("Lời cũ", original.Translations.Find(matchedTranslationId)!.Text);
    }

    private static AppDbContext OpenContext(string path, SqliteOpenMode mode = SqliteOpenMode.ReadOnly) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(ConnectionString(path, mode)).Options);

    private static string ConnectionString(string path, SqliteOpenMode mode) =>
        new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString();

    private sealed class TestDatabases : IDisposable
    {
        public DirectoryInfo Directory { get; } = System.IO.Directory.CreateTempSubdirectory("foodguide-seed-");

        public void Dispose() => Directory.Delete(recursive: true);
    }
}
