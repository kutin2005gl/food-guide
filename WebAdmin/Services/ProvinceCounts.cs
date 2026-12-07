using FoodGuide.Shared;

namespace WebAdmin.Services;

/// <summary>Đếm mục theo khóa tỉnh rồi cộng theo miền, cho trang cần số khác với mặc định của thanh miền/tỉnh.</summary>
public static class ProvinceCounts
{
    /// <summary>Mỗi phần tử là tỉnh của một mục (ví dụ một tour).</summary>
    public static Dictionary<string, int> From(IEnumerable<ProvinceInfo> provinces) =>
        provinces.GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.Count());

    /// <summary>Tổng của một miền; null = toàn quốc (gồm cả "Chưa rõ tỉnh").</summary>
    public static int InRegion(IReadOnlyDictionary<string, int> counts, Region? region) => counts
        .Where(pair => region == null || RegionCatalog.FindByKey(pair.Key)?.Region == region)
        .Sum(pair => pair.Value);
}
