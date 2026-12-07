using System.Globalization;
using FoodGuide.Shared;

namespace WebAdmin.Services;

/// <summary>Một POI như trang quản trị cần (đủ cho QR, Tour). Đọc thẳng từ <c>GET /api/Poi</c>.</summary>
public sealed class PoiNode
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string? Province { get; init; }
    public string? Category { get; init; }
    public int? ParentPoiId { get; init; }
    public string? ParentName { get; init; }
    public int? ChildCount { get; init; }
    public bool? IsVerified { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }

    public bool Approved => IsVerified != false;

    public bool IsShop => ParentPoiId != null;

    // Cùng định nghĩa với trang Điểm đến: không có khu cha và (đã có quán hoặc có loại hợp lệ).
    public bool IsArea => ParentPoiId == null &&
        (ChildCount > 0 || PoiCategories.All.Any(c => c.Code == Category));

    public ProvinceInfo ProvinceInfo => RegionCatalog.Resolve(Province);

    public bool HasCoordinates => Latitude is >= -90 and <= 90 && Longitude is >= -180 and <= 180 &&
        (Latitude != 0 || Longitude != 0);
}

/// <summary>Một nhóm "khu ▸ quán". <see cref="AreaId"/> = 0 là nhóm các điểm lẻ chưa thuộc khu nào.</summary>
public sealed record PoiGroup(int AreaId, string Title, ProvinceInfo Province, IReadOnlyList<PoiNode> Items)
{
    public const string OrphanTitle = "Điểm chưa gán khu";
}

public static class PoiGrouping
{
    /// <summary>
    /// Gom các POI thành nhóm khu ▸ quán. Khu đứng đầu nhóm, quán xếp theo tên.
    /// Quán có mặt mà khu của nó không nằm trong danh sách vẫn được gom dưới tên khu (nếu biết).
    /// Nhóm xếp theo tỉnh (chưa rõ tỉnh ở cuối) rồi theo tên khu.
    /// </summary>
    public static List<PoiGroup> Build(IEnumerable<PoiNode> pois)
    {
        var groups = new Dictionary<int, List<PoiNode>>();
        var titles = new Dictionary<int, string>();
        foreach (var poi in pois)
        {
            var key = poi.IsShop ? poi.ParentPoiId!.Value : poi.IsArea ? poi.Id : 0;
            if (!groups.TryGetValue(key, out var items))
            {
                groups[key] = items = [];
            }

            items.Add(poi);
            if (poi.IsArea)
            {
                titles[key] = poi.Name;
            }
            else if (poi.IsShop && !titles.ContainsKey(key) && !string.IsNullOrWhiteSpace(poi.ParentName))
            {
                titles[key] = poi.ParentName!;
            }
        }

        return groups
            .Select(pair =>
            {
                var items = pair.Value
                    .OrderBy(p => p.IsArea ? 0 : 1)
                    .ThenBy(p => p.Name, StringComparer.CurrentCulture)
                    .ToList();
                var title = pair.Key == 0 ? PoiGroup.OrphanTitle : titles.GetValueOrDefault(pair.Key, items[0].Name);
                return new PoiGroup(pair.Key, title, items[0].ProvinceInfo, items);
            })
            .OrderBy(g => g.AreaId == 0)
            .ThenBy(g => g.Province.Key == RegionCatalog.UnknownProvinceKey)
            .ThenBy(g => g.Province.Name, StringComparer.CurrentCulture)
            .ThenBy(g => g.Title, StringComparer.CurrentCulture)
            .ToList();
    }
}

public static class GeoMath
{
    private const double EarthRadiusMeters = 6_371_000;
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>Khoảng cách đường chim bay giữa hai tọa độ (công thức haversine), tính bằng mét.</summary>
    public static double HaversineMeters(double lat1, double lng1, double lat2, double lng2)
    {
        const double rad = Math.PI / 180;
        var sinLat = Math.Sin((lat2 - lat1) * rad / 2);
        var sinLng = Math.Sin((lng2 - lng1) * rad / 2);
        var h = sinLat * sinLat + sinLng * sinLng * Math.Cos(lat1 * rad) * Math.Cos(lat2 * rad);
        return 2 * EarthRadiusMeters * Math.Asin(Math.Sqrt(Math.Clamp(h, 0, 1)));
    }

    /// <summary>Tổng độ dài các đoạn nối liên tiếp; điểm chưa có tọa độ bị bỏ qua. null nếu chưa đủ hai điểm có tọa độ.</summary>
    public static double? RouteMeters(IEnumerable<PoiNode> stops)
    {
        var located = stops.Where(s => s.HasCoordinates).ToList();
        if (located.Count < 2)
        {
            return null;
        }

        double total = 0;
        for (var i = 1; i < located.Count; i++)
        {
            total += HaversineMeters(located[i - 1].Latitude, located[i - 1].Longitude, located[i].Latitude, located[i].Longitude);
        }

        return total;
    }

    /// <summary>"450 m" hoặc "1,2 km".</summary>
    public static string FormatLength(double meters) => meters < 1000
        ? $"{Math.Round(meters / 10) * 10:0} m"
        : $"{(meters / 1000).ToString("0.0", Vietnamese)} km";
}
