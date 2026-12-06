namespace WebAPI.Monitoring;

public enum LoginOutcome
{
    Success,
    Failure,
    Locked
}

public sealed record LoginAttemptDto(DateTime TimeUtc, string Username, string? Ip, string Result);

public sealed record LoginSummaryDto(
    int Successes24h,
    int Failures24h,
    int Locked24h,
    int MaxFailures,
    int LockMinutes,
    List<LoginAttemptDto> Recent);

// Records login attempts and locks a username after MaxFailures consecutive failures.
// In memory only: it resets when the API restarts. Passwords are never passed in here.
public sealed class LoginSecurityStore(TimeProvider time)
{
    public const int MaxFailures = 5;
    public const int LockMinutes = 15;
    private const int MaxAttempts = 200;
    private const int MaxTrackedUsernames = 5000;
    private const int MaxUsernameLength = 64;
    private const int RecentCount = 20;

    private readonly object _gate = new();
    private readonly Queue<(DateTime Time, string Username, string? Ip, LoginOutcome Outcome)> _attempts = new();
    private readonly Dictionary<long, int[]> _hourly = [];
    private readonly Dictionary<string, UserState> _users = new(StringComparer.OrdinalIgnoreCase);

    public static string NormalizeUsername(string? username)
    {
        var clean = new string((username ?? string.Empty).Where(c => !char.IsControl(c)).ToArray()).Trim();
        return clean.Length <= MaxUsernameLength ? clean : clean[..MaxUsernameLength];
    }

    // True while the username is locked. `remaining` is how long the lock still lasts.
    public bool TryGetLock(string? username, out TimeSpan remaining)
    {
        var key = NormalizeUsername(username);
        var now = time.GetUtcNow().UtcDateTime;
        lock (_gate)
        {
            if (_users.TryGetValue(key, out var state) && state.LockedUntil is DateTime until)
            {
                if (until > now)
                {
                    remaining = until - now;
                    return true;
                }

                _users.Remove(key); // The lock has expired: start counting from zero.
            }
        }

        remaining = TimeSpan.Zero;
        return false;
    }

    // Returns true when this failure is the one that locks the username.
    public bool RecordFailure(string? username, string? ip, bool countsTowardLock = true)
    {
        var key = NormalizeUsername(username);
        var now = time.GetUtcNow().UtcDateTime;
        lock (_gate)
        {
            AddAttempt(now, key, ip, LoginOutcome.Failure);
            if (!countsTowardLock) return false;

            if (!_users.TryGetValue(key, out var state))
            {
                if (_users.Count >= MaxTrackedUsernames)
                    foreach (var stale in _users.Where(pair => pair.Value.LockedUntil is null).Select(pair => pair.Key).ToList())
                        _users.Remove(stale);
                _users[key] = state = new UserState();
            }

            state.Failures++;
            if (state.Failures < MaxFailures) return false;

            state.LockedUntil = now.AddMinutes(LockMinutes);
            return true;
        }
    }

    public void RecordLocked(string? username, string? ip)
    {
        lock (_gate)
            AddAttempt(time.GetUtcNow().UtcDateTime, NormalizeUsername(username), ip, LoginOutcome.Locked);
    }

    public void RecordSuccess(string? username, string? ip)
    {
        var key = NormalizeUsername(username);
        lock (_gate)
        {
            AddAttempt(time.GetUtcNow().UtcDateTime, key, ip, LoginOutcome.Success);
            _users.Remove(key);
        }
    }

    public LoginSummaryDto Snapshot()
    {
        var now = time.GetUtcNow().UtcDateTime;
        var firstHour = HourOf(now) - 23;
        lock (_gate)
        {
            var totals = new int[3];
            foreach (var (hour, counts) in _hourly)
            {
                if (hour < firstHour) continue;
                for (var i = 0; i < totals.Length; i++) totals[i] += counts[i];
            }

            var recent = _attempts.Reverse().Take(RecentCount)
                .Select(a => new LoginAttemptDto(a.Time, a.Username, a.Ip, a.Outcome.ToString().ToLowerInvariant()))
                .ToList();
            return new LoginSummaryDto(totals[(int)LoginOutcome.Success], totals[(int)LoginOutcome.Failure],
                totals[(int)LoginOutcome.Locked], MaxFailures, LockMinutes, recent);
        }
    }

    private void AddAttempt(DateTime now, string username, string? ip, LoginOutcome outcome)
    {
        _attempts.Enqueue((now, username, ip, outcome));
        while (_attempts.Count > MaxAttempts) _attempts.Dequeue();

        var hour = HourOf(now);
        if (!_hourly.TryGetValue(hour, out var counts)) _hourly[hour] = counts = new int[3];
        counts[(int)outcome]++;
        foreach (var old in _hourly.Keys.Where(h => h < hour - 24).ToList()) _hourly.Remove(old);
    }

    private static long HourOf(DateTime utc) => new DateTimeOffset(utc, TimeSpan.Zero).ToUnixTimeSeconds() / 3600;

    private sealed class UserState
    {
        public int Failures;
        public DateTime? LockedUntil;
    }
}
