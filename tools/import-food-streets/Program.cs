using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WebAPI.Data;
using WebAPI.Models.Entities;

namespace ImportFoodStreets;

public static class Program
{
    private const string Usage = "Usage: dotnet run --project tools/import-food-streets -- --db <path> --input <dir> [--apply]";
    private const string Source = "ai-research-51";

    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    public static int Run(string[] args, TextWriter output, TextWriter errors)
    {
        if (args is ["--help"])
        {
            output.WriteLine(Usage);
            return 0;
        }

        if (args.Length is < 4 or > 5 || args[0] != "--db" || args[2] != "--input" ||
            string.IsNullOrWhiteSpace(args[1]) || string.IsNullOrWhiteSpace(args[3]) ||
            (args.Length == 5 && args[4] != "--apply"))
        {
            errors.WriteLine(Usage);
            return 2;
        }

        try
        {
            var dbPath = Path.GetFullPath(args[1]);
            var files = ReadInputs(args[3]);
            var apply = args.Length == 5;
            using var connection = OpenDatabase(dbPath, apply ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadOnly);
            connection.Open();
            using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);

            // Block concurrent writes while planning and taking a consistent pre-import backup.
            using var transaction = connection.BeginTransaction(deferred: !apply);
            db.Database.UseTransaction(transaction);
            var existing = db.Pois.Where(p => p.ExternalKey != null).ToDictionary(p => p.ExternalKey!);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var summaries = files.Select(file => StageFile(db, file, existing, seen)).ToArray();

            if (apply)
            {
                output.WriteLine($"Backup: {BackupDatabase(dbPath)}");
                db.SaveChanges();
                transaction.Commit();
            }

            output.WriteLine($"{(apply ? "Applied" : "Dry run")}: {dbPath}");
            foreach (var summary in summaries)
                output.WriteLine(summary);
            return 0;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or SqliteException
            or InvalidOperationException or ArgumentException or DbUpdateException or JsonException)
        {
            errors.WriteLine(error.GetBaseException().Message);
            return 1;
        }
    }

    private static InputFile[] ReadInputs(string directory)
    {
        var files = Directory.EnumerateFiles(directory, "*.json")
            .Where(path => !path.EndsWith(".orig.json", StringComparison.OrdinalIgnoreCase) &&
                !Path.GetFileName(path).Equals("geocode-stats.json", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(path =>
            {
                try
                {
                    var points = JsonSerializer.Deserialize<ResearchPoint?[]>(File.ReadAllText(path))
                        ?? throw new JsonException("Expected a JSON array.");
                    return new InputFile(Path.GetFileName(path), points);
                }
                catch (JsonException error)
                {
                    throw new InvalidDataException($"{Path.GetFileName(path)}: {error.Message}");
                }
            })
            .ToArray();

        return files.Length > 0 ? files : throw new InvalidDataException("No input JSON files found.");
    }

    private static string StageFile(AppDbContext db, InputFile file, Dictionary<string, Poi> existing, HashSet<string> seen)
    {
        var slug = Path.GetFileNameWithoutExtension(file.Name).ToLowerInvariant();
        int inserted = 0, updated = 0;
        var skipped = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var point in file.Points)
        {
            var reason = SkipReason(point);
            if (reason is null)
            {
                var key = $"{slug}:{NormalizeName(point!.Name!)}";
                if (!seen.Add(key))
                {
                    reason = "duplicate input key";
                }
                else if (!existing.TryGetValue(key, out var poi))
                {
                    poi = new Poi { ExternalKey = key, DataSource = Source, IsVerified = false, CreatedAt = DateTime.UtcNow };
                    MapPoint(poi, point);
                    db.Pois.Add(poi);
                    inserted++;
                    continue;
                }
                else if (poi.DataSource != Source)
                {
                    reason = "key belongs to another data source";
                }
                else if (poi.IsVerified)
                {
                    reason = "already verified";
                }
                else
                {
                    MapPoint(poi, point);
                    if (db.Entry(poi).State == EntityState.Modified)
                    {
                        updated++;
                        continue;
                    }
                    reason = "unchanged";
                }
            }

            skipped[reason] = skipped.GetValueOrDefault(reason) + 1;
        }

        var reasons = string.Join(", ", skipped.Select(pair => $"{pair.Value} {pair.Key}"));
        return $"{file.Name}: {inserted} inserted, {updated} updated, {skipped.Values.Sum()} skipped" +
            (reasons.Length == 0 ? "" : $" ({reasons})");
    }

    private static string? SkipReason(ResearchPoint? point)
    {
        if (point is null || string.IsNullOrWhiteSpace(point.Name))
            return "missing name";
        if (string.Equals(point.GeocodeStatus?.Trim(), "not_found", StringComparison.OrdinalIgnoreCase))
            return "geocode not_found";
        if (point.Latitude is null || point.Longitude is null)
            return "missing coordinates";
        if (point.Latitude is < -90 or > 90 || point.Longitude is < -180 or > 180)
            return "coordinates out of range";
        if (point.Category is not ("pho_am_thuc" or "khu_am_thuc" or "cho" or "cho_dem"))
            return "unsupported category";
        return null;
    }

    private static string NormalizeName(string name) =>
        string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .ToLowerInvariant().Normalize(NormalizationForm.FormC);

    private static void MapPoint(Poi poi, ResearchPoint point)
    {
        var dishes = string.Join(", ", (point.SignatureDishes ?? []).Where(dish => !string.IsNullOrWhiteSpace(dish)));
        var description = point.Description?.Trim() ?? "";
        poi.Name = point.Name!.Trim();
        poi.Description = dishes.Length == 0 ? description : $"{description}\n\nMón nổi bật: {dishes}".TrimStart();
        poi.Latitude = point.Latitude!.Value;
        poi.Longitude = point.Longitude!.Value;
        poi.Province = point.Province;
        poi.Category = point.Category;
        poi.Address = point.Address;
        poi.OpeningHours = point.OpeningHours;
        poi.SourceUrls = point.SourceUrls is null ? null : JsonSerializer.Serialize(point.SourceUrls);
        poi.Warnings = point.Warnings is null ? null : JsonSerializer.Serialize(point.Warnings);
        poi.RadiusMeters = point.Category is "pho_am_thuc" or "khu_am_thuc" ? 80 : 60;
    }

    private static string BackupDatabase(string dbPath)
    {
        var timestamp = DateTime.UtcNow;
        var backupPath = BackupPath(dbPath, timestamp);
        while (File.Exists(backupPath))
            backupPath = BackupPath(dbPath, timestamp = timestamp.AddSeconds(1));

        var partialPath = $"{backupPath}.{Guid.NewGuid():N}.partial";
        using (File.Open(partialPath, FileMode.CreateNew, FileAccess.Write)) { }
        try
        {
            using (var source = OpenDatabase(dbPath, SqliteOpenMode.ReadOnly))
            using (var backup = OpenDatabase(partialPath, SqliteOpenMode.ReadWrite))
            {
                source.Open();
                backup.Open();
                // A raw file copy can miss committed data in the SQLite WAL.
                source.BackupDatabase(backup);
            }
            File.Move(partialPath, backupPath);
            return backupPath;
        }
        finally
        {
            File.Delete(partialPath);
        }
    }

    private static string BackupPath(string dbPath, DateTime timestamp) =>
        $"{dbPath}.backup-{timestamp.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}";

    private static SqliteConnection OpenDatabase(string path, SqliteOpenMode mode) =>
        new(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString());

    private sealed record InputFile(string Name, ResearchPoint?[] Points);

    private sealed record ResearchPoint(
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("province")] string? Province,
        [property: JsonPropertyName("type")] string? Category,
        [property: JsonPropertyName("address")] string? Address,
        [property: JsonPropertyName("opening_hours")] string? OpeningHours,
        [property: JsonPropertyName("description_vi")] string? Description,
        [property: JsonPropertyName("signature_dishes")] string[]? SignatureDishes,
        [property: JsonPropertyName("source_urls")] string[]? SourceUrls,
        [property: JsonPropertyName("warnings")] string[]? Warnings,
        [property: JsonPropertyName("lat")] double? Latitude,
        [property: JsonPropertyName("lng")] double? Longitude,
        [property: JsonPropertyName("geocode_status")] string? GeocodeStatus);
}
