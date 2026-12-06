using System.Text.RegularExpressions;

namespace WebAPI.Monitoring;

public sealed record ErrorGroupDto(DateTime LastSeenUtc, string Level, string Source, string Message, int Count);

// Groups identical Warning/Error entries (same level, source and message) with a counter.
// In memory only, at most MaxGroups groups. Messages are redacted before they are stored.
public sealed class ErrorLogStore(TimeProvider time)
{
    public const string ErrorLevel = "error";
    public const string WarningLevel = "warning";
    private const int MaxGroups = 200;
    private const int MaxMessageLength = 300;
    private const int ReturnedGroups = 50;

    private static readonly (Regex Pattern, string Replacement)[] Redactions =
    [
        (new Regex(@"eyJ[\w-]+\.[\w-]+\.[\w-]+", RegexOptions.Compiled), "***"),
        (new Regex(@"Bearer\s+[\w\-.~+/]+=*", RegexOptions.Compiled | RegexOptions.IgnoreCase), "Bearer ***"),
        (new Regex(@"(?<name>(?:subscription[-_ ]?key|api[-_ ]?key|key|secret|token|password|pwd|authorization))\s*[=:]\s*[^\s;,""']+",
            RegexOptions.Compiled | RegexOptions.IgnoreCase), "${name}=***"),
        (new Regex(@"(?<name>Data Source|Server|Host|User Id|Uid)\s*=\s*[^;]+",
            RegexOptions.Compiled | RegexOptions.IgnoreCase), "${name}=***")
    ];

    private readonly object _gate = new();
    private readonly Dictionary<(string Level, string Source, string Message), Group> _groups = [];

    public static string Sanitize(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var clean = new string(text.Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Trim();
        foreach (var (pattern, replacement) in Redactions)
            clean = pattern.Replace(clean, replacement);
        return clean.Length <= MaxMessageLength ? clean : clean[..MaxMessageLength] + "…";
    }

    public void Add(string level, string source, string? message)
    {
        var key = (level, Sanitize(source), Sanitize(message));
        var now = time.GetUtcNow().UtcDateTime;
        lock (_gate)
        {
            if (_groups.TryGetValue(key, out var group))
            {
                group.Count++;
                group.LastSeenUtc = now;
                return;
            }

            if (_groups.Count >= MaxGroups)
                _groups.Remove(_groups.MinBy(pair => pair.Value.LastSeenUtc).Key);
            _groups[key] = new Group { LastSeenUtc = now, Count = 1 };
        }
    }

    public List<ErrorGroupDto> Snapshot(string? level)
    {
        lock (_gate)
        {
            return _groups
                .Where(pair => level is null || pair.Key.Level == level)
                .OrderByDescending(pair => pair.Value.LastSeenUtc)
                .Take(ReturnedGroups)
                .Select(pair => new ErrorGroupDto(
                    pair.Value.LastSeenUtc, pair.Key.Level, pair.Key.Source, pair.Key.Message, pair.Value.Count))
                .ToList();
        }
    }

    private sealed class Group
    {
        public DateTime LastSeenUtc;
        public int Count;
    }
}

// Sends every Warning, Error and Critical log entry to the ErrorLogStore.
public sealed class ErrorLogProvider(ErrorLogStore store) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new StoreLogger(store, categoryName);

    public void Dispose()
    {
    }

    private sealed class StoreLogger(ErrorLogStore store, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel is >= LogLevel.Warning and < LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            try
            {
                // Only the exception type is kept: its message or stack can contain secrets.
                var message = formatter(state, null);
                if (exception is not null) message += $" ({exception.GetType().Name})";
                store.Add(logLevel >= LogLevel.Error ? ErrorLogStore.ErrorLevel : ErrorLogStore.WarningLevel,
                    category[(category.LastIndexOf('.') + 1)..], message);
            }
            catch
            {
                // Logging must never break the request.
            }
        }
    }
}
