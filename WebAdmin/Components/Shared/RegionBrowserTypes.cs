using WebAdmin.Services;

namespace WebAdmin.Components.Shared;

/// <summary>Chỉ số một mục đóng góp vào thanh tiến độ của thẻ tỉnh: xanh = First, cam = Second, còn lại xám.</summary>
public enum RegionMetric
{
    Other,
    First,
    Second
}

/// <summary>Một mục cần gom nhóm theo miền/tỉnh. <paramref name="Province"/> là tên tỉnh như lưu trong DB (có thể null).</summary>
public readonly record struct RegionBrowserEntry(string? Province, RegionMetric Metric = RegionMetric.Other);

/// <summary>Số liệu của một miền hoặc một tỉnh, dùng để trang tự viết dòng tóm tắt.</summary>
public sealed record RegionStats(int Total, int First, int Second, string? ProvinceKey = null);

/// <summary>Lựa chọn hiện tại: miền (null = toàn quốc) và khóa tỉnh (null = cả miền).</summary>
public sealed record RegionSelection(Region? Region, string? ProvinceKey)
{
    public const string RegionQuery = "mien";
    public const string ProvinceQuery = "tinh";

    public static RegionSelection All { get; } = new(null, null);

    /// <summary>Đọc ?mien=&amp;tinh=; giá trị không hợp lệ hoặc tỉnh không thuộc miền thì bỏ qua.</summary>
    public static RegionSelection FromQuery(string? mien, string? tinh)
    {
        var region = RegionCatalog.ParseRegionSlug(mien);
        var province = RegionCatalog.FindByKey(tinh);
        if (province == null)
        {
            return new RegionSelection(region, null);
        }

        if (region != null && province.Region != region)
        {
            return new RegionSelection(region, null);
        }

        return new RegionSelection(region, province.Key);
    }

    /// <summary>Có tỉnh/miền nào đang được chọn không (false = toàn quốc).</summary>
    public bool IsScoped => Region != null || ProvinceKey != null;
}
