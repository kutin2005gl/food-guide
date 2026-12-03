using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace FoodGuideApp.Services;

/// <summary>Một điểm dừng của tour đã có toạ độ, theo thứ tự đi.</summary>
public sealed record TourStop(int Order, int PoiId, string Name, double Latitude, double Longitude);

/// <summary>Lộ trình đi bộ nối các điểm dừng của tour.</summary>
public sealed record TourRoute(
    IReadOnlyList<double[]> Path,
    double DistanceMeters,
    double DurationSeconds,
    bool IsEstimated,
    IReadOnlyList<double> LegMeters);

/// <summary>
/// Lấy đường đi bộ thật giữa các điểm dừng từ OSRM (profile foot, dịch vụ công khai của openstreetmap.de).
/// Nếu OSRM lỗi hoặc quá 5 giây thì trả về đường thẳng ước lượng với tốc độ đi bộ ~4,5 km/h.
/// </summary>
public class TourRouteService
{
    // Dịch vụ định tuyến công khai (không phải API của dự án), profile đi bộ.
    public const string OsrmFootRouteBaseUrl = "https://routing.openstreetmap.de/routed-foot/route/v1/foot/";

    public static readonly TimeSpan RouteTimeout = TimeSpan.FromSeconds(5);

    // Tốc độ đi bộ dùng khi phải ước lượng (km/h).
    public const double FallbackWalkingSpeedKmh = 4.5;

    // Máy chủ định tuyến công khai yêu cầu client tự xưng tên; thiếu User-Agent dễ bị trả 403.
    private static readonly HttpClient SharedClient = new()
    {
        Timeout = RouteTimeout,
        DefaultRequestHeaders = { { "User-Agent", "FoodGuideApp/1.0" } }
    };

    private readonly HttpClient _httpClient;

    public TourRouteService() : this(SharedClient) { }

    public TourRouteService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<TourRoute> GetWalkingRouteAsync(IReadOnlyList<TourStop> stops, CancellationToken cancellationToken = default)
    {
        if (stops.Count < 2)
            return BuildEstimatedRoute(stops);

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(RouteTimeout);

            using var response = await _httpClient.GetAsync(BuildOsrmUrl(stops), timeout.Token);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            var route = await ParseOsrmResponseAsync(stream, timeout.Token);
            if (route != null)
                return route;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            Debug.WriteLine($"[TOUR ROUTE] OSRM lỗi, dùng lộ trình ước lượng: {ex.Message}");
        }

        return BuildEstimatedRoute(stops);
    }

    public static string BuildOsrmUrl(IReadOnlyList<TourStop> stops)
    {
        var coordinates = string.Join(';', stops.Select(s =>
            string.Create(CultureInfo.InvariantCulture, $"{s.Longitude:0.######},{s.Latitude:0.######}")));

        return $"{OsrmFootRouteBaseUrl}{coordinates}?overview=full&geometries=geojson";
    }

    private static async Task<TourRoute?> ParseOsrmResponseAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;

        if (!root.TryGetProperty("code", out var code) || code.GetString() != "Ok")
            return null;
        if (!root.TryGetProperty("routes", out var routes) || routes.GetArrayLength() == 0)
            return null;

        var route = routes[0];
        var path = new List<double[]>();
        foreach (var point in route.GetProperty("geometry").GetProperty("coordinates").EnumerateArray())
        {
            // GeoJSON là [lng, lat]; Leaflet cần [lat, lng].
            path.Add(new[] { Math.Round(point[1].GetDouble(), 6), Math.Round(point[0].GetDouble(), 6) });
        }

        if (path.Count < 2)
            return null;

        return new TourRoute(
            path,
            route.GetProperty("distance").GetDouble(),
            route.GetProperty("duration").GetDouble(),
            IsEstimated: false,
            LegMeters: route.GetProperty("legs").EnumerateArray()
                .Select(leg => leg.GetProperty("distance").GetDouble()).ToList());
    }

    public static TourRoute BuildEstimatedRoute(IReadOnlyList<TourStop> stops)
    {
        var path = stops.Select(s => new[] { s.Latitude, s.Longitude }).ToList();

        var legs = new List<double>();
        for (int i = 1; i < stops.Count; i++)
            legs.Add(HaversineMeters(stops[i - 1], stops[i]));

        double meters = legs.Sum();
        double seconds = meters / (FallbackWalkingSpeedKmh * 1000 / 3600);
        return new TourRoute(path, meters, seconds, IsEstimated: true, legs);
    }

    private static double HaversineMeters(TourStop a, TourStop b)
    {
        const double earthRadius = 6371000;
        double dLat = ToRadians(b.Latitude - a.Latitude);
        double dLng = ToRadians(b.Longitude - a.Longitude);
        double h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(ToRadians(a.Latitude)) * Math.Cos(ToRadians(b.Latitude)) *
                   Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        return 2 * earthRadius * Math.Asin(Math.Sqrt(h));
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
