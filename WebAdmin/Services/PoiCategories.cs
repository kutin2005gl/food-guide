namespace WebAdmin.Services;

/// <summary>Nhãn tiếng Việt cho mã loại địa điểm do công cụ nhập dữ liệu ghi.</summary>
public static class PoiCategories
{
    public const string Unclassified = "Chưa phân loại";

    private static readonly (string Code, string Label)[] Known =
    [
        ("pho_am_thuc", "Phố ẩm thực"),
        ("cho", "Chợ"),
        ("cho_dem", "Chợ đêm"),
        ("khu_am_thuc", "Khu ẩm thực"),
    ];

    public static IReadOnlyList<(string Code, string Label)> All => Known;

    public static string Label(string? category)
    {
        foreach (var (code, label) in Known)
        {
            if (code == category)
            {
                return label;
            }
        }

        return Unclassified;
    }
}
