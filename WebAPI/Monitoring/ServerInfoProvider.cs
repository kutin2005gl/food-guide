using System.Diagnostics;
using System.Reflection;
using Microsoft.Data.Sqlite;

namespace WebAPI.Monitoring;

public sealed record ServerInfoDto(
    string Version,
    string Environment,
    DateTime StartedAtUtc,
    long UptimeSeconds,
    long WorkingSetBytes,
    long StorageBytes,
    DateTime? LastBackupUtc);

public sealed class ServerInfoProvider(IWebHostEnvironment environment, TimeProvider time)
{
    private static readonly DateTime StartedAtUtc = Process.GetCurrentProcess().StartTime.ToUniversalTime();
    private static readonly TimeSpan StorageCacheDuration = TimeSpan.FromSeconds(60);

    private readonly object _gate = new();
    private DateTime _storageAt = DateTime.MinValue;
    private long _storageBytes;

    public ServerInfoDto Get(string? connectionString)
    {
        var now = time.GetUtcNow().UtcDateTime;
        return new ServerInfoDto(Version(), environment.EnvironmentName, StartedAtUtc,
            (long)Uptime(time).TotalSeconds, Environment.WorkingSet, StorageBytes(now), LastBackup(connectionString));
    }

    public static TimeSpan Uptime(TimeProvider time) =>
        TimeSpan.FromTicks(Math.Max(0, (time.GetUtcNow().UtcDateTime - StartedAtUtc).Ticks));

    // The SDK appends "+<commit sha>" to the informational version when it builds inside a git repo.
    public static string Version()
    {
        var info = typeof(ServerInfoProvider).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "dev";
        var plus = info.IndexOf('+');
        if (plus < 0) return info;
        var sha = info[(plus + 1)..];
        return $"{info[..plus]} · {sha[..Math.Min(7, sha.Length)]}";
    }

    public static FileInfo? DatabaseFile(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return null;
        try
        {
            var builder = new SqliteConnectionStringBuilder(connectionString);
            if (builder.Mode == SqliteOpenMode.Memory || string.IsNullOrEmpty(builder.DataSource) ||
                builder.DataSource.Contains(":memory:", StringComparison.OrdinalIgnoreCase))
                return null;
            return new FileInfo(Path.GetFullPath(builder.DataSource));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    public static string FormatBytes(long bytes)
    {
        var text = bytes switch
        {
            < 1024 => $"{bytes} B",
            < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
            < 1024L * 1024 * 1024 => $"{bytes / 1024.0 / 1024:0.#} MB",
            _ => $"{bytes / 1024.0 / 1024 / 1024:0.##} GB"
        };
        return text.Replace('.', ',');
    }

    public static string FormatDuration(TimeSpan span) => span.TotalMinutes < 1 ? $"{(int)span.TotalSeconds} giây"
        : span.TotalHours < 1 ? $"{(int)span.TotalMinutes} phút"
        : span.TotalDays < 1 ? $"{(int)span.TotalHours} giờ {span.Minutes} phút"
        : $"{(int)span.TotalDays} ngày {span.Hours} giờ";

    private long StorageBytes(DateTime now)
    {
        lock (_gate)
        {
            if (now - _storageAt < StorageCacheDuration) return _storageBytes;
            var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
            _storageBytes = DirectorySize(Path.Combine(webRoot, "images")) + DirectorySize(Path.Combine(webRoot, "audio"));
            _storageAt = now;
            return _storageBytes;
        }
    }

    private static long DirectorySize(string path)
    {
        try
        {
            return Directory.Exists(path)
                ? new DirectoryInfo(path).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length)
                : 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }

    private static DateTime? LastBackup(string? connectionString)
    {
        var database = DatabaseFile(connectionString);
        if (database?.Directory is not { Exists: true } folder) return null;
        try
        {
            return folder.EnumerateFiles($"{database.Name}.backup-*")
                .Select(f => (DateTime?)f.LastWriteTimeUtc).Max();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
