namespace WebAPI.Monitoring;

public sealed record EndpointStatDto(string Method, string Route, int Count, double AverageMs);

public sealed record LatencyBucketDto(DateTime StartUtc, int Count, int P95Ms);

public sealed record PerformanceDto(
    DateTime SinceUtc,
    DateTime GeneratedAtUtc,
    int Count,
    int MedianMs,
    int P95Ms,
    double ServerErrorPercent,
    int ThresholdMs,
    List<LatencyBucketDto> Buckets,
    List<EndpointStatDto> Slowest);

// Keeps the last 60 minutes of API request timings in memory (30 buckets of 2 minutes).
// Memory is bounded: a bucket keeps at most MaxSamplesPerBucket durations and MaxEndpointsPerBucket routes.
public sealed class RequestMetricsStore(TimeProvider time)
{
    public const int BucketMinutes = 2;
    public const int BucketCount = 30;
    public const int ThresholdMs = 500;
    private const int MaxSamplesPerBucket = 2000;
    private const int MaxEndpointsPerBucket = 100;
    private const string OtherEndpoint = "OTHER (nhiều route khác)";

    private readonly object _gate = new();
    private readonly Bucket?[] _ring = new Bucket?[BucketCount];
    private readonly DateTime _sinceUtc = time.GetUtcNow().UtcDateTime;

    public void Record(string method, string route, int statusCode, double elapsedMs)
    {
        var ms = (int)Math.Min(int.MaxValue, Math.Max(0, Math.Round(elapsedMs)));
        var index = IndexOf(time.GetUtcNow());
        var slot = (int)(index % BucketCount);
        var key = $"{method.ToUpperInvariant()} {route}";

        lock (_gate)
        {
            var bucket = _ring[slot];
            if (bucket is null || bucket.Index != index)
                _ring[slot] = bucket = new Bucket(index);

            bucket.Count++;
            if (statusCode >= 500) bucket.ServerErrors++;

            if (bucket.Durations.Count < MaxSamplesPerBucket)
                bucket.Durations.Add(ms);
            else
            {
                var replace = Random.Shared.NextInt64(bucket.Count);
                if (replace < MaxSamplesPerBucket) bucket.Durations[(int)replace] = ms;
            }

            if (!bucket.Endpoints.ContainsKey(key) && bucket.Endpoints.Count >= MaxEndpointsPerBucket)
                key = OtherEndpoint;
            bucket.Endpoints.TryGetValue(key, out var stat);
            bucket.Endpoints[key] = (stat.Count + 1, stat.TotalMs + ms);
        }
    }

    public PerformanceDto Snapshot()
    {
        var now = time.GetUtcNow();
        var current = IndexOf(now);
        var first = current - BucketCount + 1;
        var all = new List<int>();
        var endpoints = new Dictionary<string, (int Count, long TotalMs)>();
        var buckets = new List<LatencyBucketDto>(BucketCount);
        long count = 0, errors = 0;

        lock (_gate)
        {
            for (var index = first; index <= current; index++)
            {
                var bucket = _ring[(int)(index % BucketCount)];
                var start = DateTimeOffset.FromUnixTimeSeconds(index * BucketMinutes * 60).UtcDateTime;
                if (bucket is null || bucket.Index != index)
                {
                    buckets.Add(new LatencyBucketDto(start, 0, 0));
                    continue;
                }

                count += bucket.Count;
                errors += bucket.ServerErrors;
                all.AddRange(bucket.Durations);
                buckets.Add(new LatencyBucketDto(start, bucket.Count, Percentile(bucket.Durations, 95)));
                foreach (var (key, stat) in bucket.Endpoints)
                {
                    endpoints.TryGetValue(key, out var total);
                    endpoints[key] = (total.Count + stat.Count, total.TotalMs + stat.TotalMs);
                }
            }
        }

        var slowest = endpoints
            .Select(pair =>
            {
                var space = pair.Key.IndexOf(' ');
                return new EndpointStatDto(pair.Key[..space], pair.Key[(space + 1)..], pair.Value.Count,
                    Math.Round(pair.Value.TotalMs / (double)pair.Value.Count, 1));
            })
            .OrderByDescending(e => e.AverageMs)
            .ThenBy(e => e.Route, StringComparer.Ordinal)
            .Take(5)
            .ToList();

        return new PerformanceDto(
            _sinceUtc, now.UtcDateTime, (int)count, Median(all), Percentile(all, 95),
            count == 0 ? 0 : Math.Round(errors * 100.0 / count, 1),
            ThresholdMs, buckets, slowest);
    }

    // Nearest-rank percentile: the smallest value with at least p% of samples at or below it.
    public static int Percentile(IReadOnlyCollection<int> samples, double percent)
    {
        if (samples.Count == 0) return 0;
        var sorted = samples.Order().ToArray();
        var rank = (int)Math.Ceiling(percent / 100.0 * sorted.Length);
        return sorted[Math.Clamp(rank, 1, sorted.Length) - 1];
    }

    public static int Median(IReadOnlyCollection<int> samples)
    {
        if (samples.Count == 0) return 0;
        var sorted = samples.Order().ToArray();
        var mid = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[mid] : (int)Math.Round((sorted[mid - 1] + sorted[mid]) / 2.0, MidpointRounding.AwayFromZero);
    }

    private static long IndexOf(DateTimeOffset moment) => moment.ToUnixTimeSeconds() / (BucketMinutes * 60);

    private sealed class Bucket(long index)
    {
        public long Index { get; } = index;
        public int Count;
        public int ServerErrors;
        public List<int> Durations { get; } = [];
        public Dictionary<string, (int Count, long TotalMs)> Endpoints { get; } = [];
    }
}
