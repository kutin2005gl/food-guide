using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WebAPI.Data;

namespace UpdateRealDb;

public static class Program
{
    private const string Usage = "Usage: dotnet run --project tools/update-real-db -- --db <path> [--dry-run | --apply]";

    public static int Main(string[] args)
    {
        if (args is ["--help"])
        {
            Console.WriteLine(Usage);
            return 0;
        }

        if (args.Length is < 2 or > 3 || args[0] != "--db" || string.IsNullOrWhiteSpace(args[1]) ||
            (args.Length == 3 && args[2] is not ("--dry-run" or "--apply")))
        {
            Console.Error.WriteLine(Usage);
            return 2;
        }

        try
        {
            var path = Path.GetFullPath(args[1]);
            var apply = args.Length == 3 && args[2] == "--apply";
            using var connection = OpenDatabase(path, apply ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadOnly);
            connection.Open();
            using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);

            // Take the SQLite writer lock before reading or backing up the current state.
            using var transaction = connection.BeginTransaction(deferred: !apply);
            db.Database.UseTransaction(transaction);
            VinhKhanhSeeder.StageUpsert(db);
            var changes = db.ChangeTracker.Entries().Count(entry => entry.State is EntityState.Added or EntityState.Modified);

            if (apply)
            {
                var backupPath = BackupDatabase(path);
                Console.WriteLine($"Backup: {backupPath}");
                db.SaveChanges();
                transaction.Commit();
            }

            Console.WriteLine($"{(apply ? "Applied" : "Dry run")}: {path} ({changes} inserts or updates).");
            return 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SqliteException
            or InvalidOperationException or ArgumentException or DbUpdateException)
        {
            Console.Error.WriteLine(error.GetBaseException().Message);
            return 1;
        }
    }

    private static string BackupDatabase(string path)
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmssfffffff'Z'", System.Globalization.CultureInfo.InvariantCulture);
        var backupPath = Path.Combine(Path.GetDirectoryName(path)!,
            $"{Path.GetFileNameWithoutExtension(path)}.backup-{timestamp}.db");
        var partialPath = Path.ChangeExtension(backupPath, ".partial.db");
        using (File.Open(partialPath, FileMode.CreateNew, FileAccess.Write)) { }

        using (var source = OpenDatabase(path, SqliteOpenMode.ReadOnly))
        using (var backup = OpenDatabase(partialPath, SqliteOpenMode.ReadWrite))
        {
            source.Open();
            backup.Open();
            // SQLite's online backup includes committed changes still in the WAL.
            source.BackupDatabase(backup);
        }

        File.Move(partialPath, backupPath);
        return backupPath;
    }

    private static SqliteConnection OpenDatabase(string path, SqliteOpenMode mode) =>
        new(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString());
}
