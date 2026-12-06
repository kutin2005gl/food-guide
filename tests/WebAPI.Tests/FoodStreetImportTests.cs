using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebAPI.Data;
using WebAPI.Models.Entities;
using Xunit;
using Importer = ImportFoodStreets.Program;

namespace WebAPI.Tests;

public sealed class FoodStreetImportTests : IDisposable
{
    private const string PreviousMigration = "20261204000000_AddTourTranslations";
    private readonly DirectoryInfo temporary = Directory.CreateTempSubdirectory("food-streets-tests-");

    private string DbPath => Path.Combine(temporary.FullName, "test.db");
    private static string InputPath => Path.Combine(AppContext.BaseDirectory, "Fixtures", "food-streets");

    [Fact]
    public async Task MigrationOnCopyVerifiesLegacyPoisAndMaintainsUniqueExternalKeys()
    {
        var originalPath = Path.Combine(temporary.FullName, "original.db");
        await using (var original = OpenDatabase(originalPath))
            await original.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        File.Copy(originalPath, DbPath);

        await using var db = OpenDatabase(DbPath);
        await db.Database.MigrateAsync();
        var pois = await db.Pois.AsNoTracking().ToArrayAsync();
        Assert.NotEmpty(pois);
        Assert.All(pois, poi =>
        {
            Assert.True(poi.IsVerified);
            Assert.Null(poi.ExternalKey);
            Assert.Null(poi.VerifiedAt);
        });

        db.Pois.Add(new Poi { Name = "Imported", ExternalKey = "city:name", IsVerified = false });
        await db.SaveChangesAsync();
        Assert.False(await db.Pois.Where(p => p.ExternalKey == "city:name").Select(p => p.IsVerified).SingleAsync());
        db.Pois.Add(new Poi { Name = "Duplicate", ExternalKey = "city:name" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        await db.Database.MigrateAsync();
        Assert.Equal(pois.Length + 1, await db.Pois.CountAsync());
    }

    [Fact]
    public async Task DryRunAndApplyBackUpAndUpsertOnlyUnverifiedRowsFromThisSource()
    {
        await using (var db = OpenDatabase(DbPath))
        {
            await db.Database.MigrateAsync();
            db.Pois.AddRange(
                new Poi { Name = "Manual POI", ExternalKey = "test-city:chợ do người dùng tạo", Latitude = 8 },
                new Poi { Name = "Phố Mẫu", Description = "Same name, manual POI" });
            await db.SaveChangesAsync();
        }

        var original = await File.ReadAllBytesAsync(DbPath);
        var dryRun = RunImport(InputPath);
        Assert.Contains("test-city.json: 2 inserted, 0 updated, 4 skipped", dryRun);
        Assert.Contains("1 duplicate input key", dryRun);
        Assert.Contains("1 key belongs to another data source", dryRun);
        Assert.Contains("1 geocode not_found", dryRun);
        Assert.Contains("1 missing coordinates", dryRun);
        Assert.Equal(original, await File.ReadAllBytesAsync(DbPath));
        Assert.Empty(temporary.GetFiles("*.backup-*"));

        var apply = RunImport(InputPath, apply: true);
        Assert.Contains("2 inserted, 0 updated, 4 skipped", apply);
        var backupPath = Assert.Single(temporary.GetFiles("*.backup-*")).FullName;
        Assert.Matches(@"\.db\.backup-\d{8}-\d{6}$", backupPath);
        await using (var backup = OpenDatabase(backupPath))
            Assert.Equal(0, await backup.Pois.CountAsync(p => p.DataSource == "ai-research-51"));

        var unchanged = RunImport(InputPath, apply: true);
        Assert.Contains("0 inserted, 0 updated, 6 skipped", unchanged);
        Assert.Contains("2 unchanged", unchanged);
        Assert.Equal(2, temporary.GetFiles("*.backup-*").Length);

        int importedId;
        await using (var db = OpenDatabase(DbPath))
        {
            var imported = await db.Pois.Where(p => p.DataSource == "ai-research-51").ToArrayAsync();
            Assert.Equal(2, imported.Length);
            var street = Assert.Single(imported, p => p.ExternalKey == "test-city:phố mẫu");
            var market = Assert.Single(imported, p => p.ExternalKey == "test-city:chợ đêm mẫu");
            Assert.All(imported, poi => { Assert.False(poi.IsVerified); Assert.True(poi.IsActive); });
            Assert.Equal("Thành phố Mẫu", street.Province);
            Assert.Equal("pho_am_thuc", street.Category);
            Assert.Equal("Đường Mẫu", street.Address);
            Assert.Equal("17:00–22:00", street.OpeningHours);
            Assert.Equal("Phố ăn uống buổi tối.\n\nMón nổi bật: Bánh xèo, Bún", street.Description);
            Assert.Equal("https://example.org/pho-mau", Assert.Single(JsonSerializer.Deserialize<string[]>(street.SourceUrls!)!));
            Assert.Equal("Cần xác nhận giờ mở cửa.", Assert.Single(JsonSerializer.Deserialize<string[]>(street.Warnings!)!));
            Assert.Equal(80, street.RadiusMeters);
            Assert.Equal(60, market.RadiusMeters);
            importedId = street.Id;
            street.IsVerified = true;
            street.Latitude = 12;
            street.VerifiedBy = "admin";
            market.IsActive = false;
            await db.SaveChangesAsync();
        }

        var updatedInput = Directory.CreateDirectory(Path.Combine(temporary.FullName, "updated")).FullName;
        var revised = (await File.ReadAllTextAsync(Path.Combine(InputPath, "test-city.json")))
            .Replace("Phố ăn uống buổi tối.", "Thông tin mới.", StringComparison.Ordinal)
            .Replace("10.8,", "10.85,", StringComparison.Ordinal);
        await File.WriteAllTextAsync(Path.Combine(updatedInput, "test-city.json"), revised);
        var updated = RunImport(updatedInput, apply: true);
        Assert.Contains("0 inserted, 1 updated, 5 skipped", updated);
        Assert.Contains("1 already verified", updated);

        await using var final = OpenDatabase(DbPath);
        var verified = await final.Pois.SingleAsync(p => p.Id == importedId);
        Assert.True(verified.IsVerified);
        Assert.Equal("admin", verified.VerifiedBy);
        Assert.Equal(12, verified.Latitude);
        Assert.StartsWith("Phố ăn uống buổi tối.", verified.Description);
        var rejected = await final.Pois.SingleAsync(p => p.ExternalKey == "test-city:chợ đêm mẫu");
        Assert.False(rejected.IsActive);
        Assert.False(rejected.IsVerified);
        Assert.Equal(10.85, rejected.Latitude);
        Assert.Equal(8, (await final.Pois.SingleAsync(p => p.Name == "Manual POI")).Latitude);
        Assert.Equal(2, await final.Pois.CountAsync(p => p.Name == "Phố Mẫu"));
        Assert.False(await final.Translations.AnyAsync(t => t.Poi!.DataSource == "ai-research-51"));
        Assert.False(await final.AudioFiles.AnyAsync(a => a.Poi!.DataSource == "ai-research-51"));
    }

    private string RunImport(string input, bool apply = false)
    {
        using var output = new StringWriter();
        using var errors = new StringWriter();
        string[] args = ["--db", DbPath, "--input", input, .. (apply ? new[] { "--apply" } : [])];
        Assert.True(Importer.Run(args, output, errors) == 0, errors.ToString());
        return output.ToString();
    }

    private static AppDbContext OpenDatabase(string path) => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlite(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()).Options);

    public void Dispose() => temporary.Delete(recursive: true);
}
