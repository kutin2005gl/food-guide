using System.Globalization;
using System.Text;

namespace WebAdmin.Services;

public enum Region
{
    Unknown,
    North,
    Central,
    South
}

/// <summary>Một tỉnh/thành sau đợt sáp nhập 01/07/2025: khóa URL, tên hiển thị ngắn và miền.</summary>
public sealed record ProvinceInfo(string Key, string Name, Region Region);

/// <summary>
/// Danh mục miền → tỉnh dùng chung cho các trang quản trị. Tên tỉnh trong DB được so khớp
/// khoan dung: bỏ khoảng trắng thừa, bỏ tiền tố "Thành phố"/"Tỉnh", không phân biệt hoa thường và dấu.
/// </summary>
public static class RegionCatalog
{
    public const string UnknownProvinceKey = "chua-ro";
    public const string UnknownProvinceName = "Chưa rõ tỉnh";

    public static readonly ProvinceInfo Unknown = new(UnknownProvinceKey, UnknownProvinceName, Region.Unknown);

    private static readonly ProvinceInfo[] Provinces =
    [
        // Miền Bắc (15)
        new("ha-noi", "Hà Nội", Region.North),
        new("hai-phong", "Hải Phòng", Region.North),
        new("tuyen-quang", "Tuyên Quang", Region.North),
        new("lao-cai", "Lào Cai", Region.North),
        new("thai-nguyen", "Thái Nguyên", Region.North),
        new("phu-tho", "Phú Thọ", Region.North),
        new("bac-ninh", "Bắc Ninh", Region.North),
        new("hung-yen", "Hưng Yên", Region.North),
        new("ninh-binh", "Ninh Bình", Region.North),
        new("quang-ninh", "Quảng Ninh", Region.North),
        new("cao-bang", "Cao Bằng", Region.North),
        new("lang-son", "Lạng Sơn", Region.North),
        new("lai-chau", "Lai Châu", Region.North),
        new("dien-bien", "Điện Biên", Region.North),
        new("son-la", "Sơn La", Region.North),
        // Miền Trung (11)
        new("thanh-hoa", "Thanh Hóa", Region.Central),
        new("nghe-an", "Nghệ An", Region.Central),
        new("ha-tinh", "Hà Tĩnh", Region.Central),
        new("quang-tri", "Quảng Trị", Region.Central),
        new("hue", "Huế", Region.Central),
        new("da-nang", "Đà Nẵng · Hội An", Region.Central),
        new("quang-ngai", "Quảng Ngãi", Region.Central),
        new("gia-lai", "Gia Lai", Region.Central),
        new("khanh-hoa", "Khánh Hòa", Region.Central),
        new("lam-dong", "Lâm Đồng", Region.Central),
        new("dak-lak", "Đắk Lắk", Region.Central),
        // Miền Nam (8)
        new("ho-chi-minh", "TP. Hồ Chí Minh", Region.South),
        new("dong-nai", "Đồng Nai", Region.South),
        new("tay-ninh", "Tây Ninh", Region.South),
        new("can-tho", "Cần Thơ", Region.South),
        new("vinh-long", "Vĩnh Long", Region.South),
        new("dong-thap", "Đồng Tháp", Region.South),
        new("ca-mau", "Cà Mau", Region.South),
        new("an-giang", "An Giang", Region.South),
    ];

    // Tên cũ/biệt danh phổ biến → khóa tỉnh hiện hành (đã gấp dấu, bỏ tiền tố).
    private static readonly Dictionary<string, string> Aliases = new()
    {
        ["hoi an"] = "da-nang",
        ["quang nam"] = "da-nang",
        ["thua thien hue"] = "hue",
        ["sai gon"] = "ho-chi-minh",
        ["tp hcm"] = "ho-chi-minh",
        ["tphcm"] = "ho-chi-minh",
        ["hcm"] = "ho-chi-minh",
        ["ho chi minh"] = "ho-chi-minh",
        ["ba ria vung tau"] = "ho-chi-minh",
        ["binh duong"] = "ho-chi-minh",
        ["dak lak"] = "dak-lak",
        ["dac lac"] = "dak-lak",
    };

    private static readonly Dictionary<string, ProvinceInfo> Lookup = BuildLookup();

    public static IReadOnlyList<ProvinceInfo> All => Provinces;

    public static string RegionName(Region region) => region switch
    {
        Region.North => "Miền Bắc",
        Region.Central => "Miền Trung",
        Region.South => "Miền Nam",
        _ => "Chưa rõ miền"
    };

    /// <summary>Mã miền dùng trên URL (?mien=bac|trung|nam).</summary>
    public static string? RegionSlug(Region region) => region switch
    {
        Region.North => "bac",
        Region.Central => "trung",
        Region.South => "nam",
        _ => null
    };

    public static Region? ParseRegionSlug(string? slug) => slug?.Trim().ToLowerInvariant() switch
    {
        "bac" => Region.North,
        "trung" => Region.Central,
        "nam" => Region.South,
        _ => null
    };

    /// <summary>Tìm tỉnh theo tên trong DB; null/không nhận ra → <see cref="Unknown"/>, không bao giờ ẩn.</summary>
    public static ProvinceInfo Resolve(string? province)
    {
        var key = Fold(StripPrefix(province));
        if (key.Length == 0)
        {
            return Unknown;
        }

        if (Lookup.TryGetValue(key, out var found))
        {
            return found;
        }

        return Aliases.TryGetValue(key, out var aliasKey)
            ? Provinces.First(p => p.Key == aliasKey)
            : Unknown;
    }

    public static ProvinceInfo? FindByKey(string? key) =>
        string.IsNullOrWhiteSpace(key)
            ? null
            : key == UnknownProvinceKey
                ? Unknown
                : Provinces.FirstOrDefault(p => p.Key == key.Trim().ToLowerInvariant());

    /// <summary>Hạ chữ thường, bỏ dấu tiếng Việt, gộp khoảng trắng — dùng để so khớp/tìm kiếm.</summary>
    public static string Fold(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        var decomposed = text.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var lastWasSpace = false;
        foreach (var ch in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var c = ch switch
            {
                'đ' or 'Đ' => 'd',
                '.' or ',' or '-' => ' ',
                _ => char.ToLowerInvariant(ch)
            };
            if (char.IsWhiteSpace(c))
            {
                if (!lastWasSpace && builder.Length > 0)
                {
                    builder.Append(' ');
                }

                lastWasSpace = true;
                continue;
            }

            lastWasSpace = false;
            builder.Append(c);
        }

        return builder.ToString().Trim();
    }

    private static string StripPrefix(string? province)
    {
        var folded = Fold(province);
        foreach (var prefix in new[] { "thanh pho ", "tinh ", "tp " })
        {
            if (folded.StartsWith(prefix, StringComparison.Ordinal))
            {
                return folded[prefix.Length..];
            }
        }

        return folded;
    }

    private static Dictionary<string, ProvinceInfo> BuildLookup()
    {
        var lookup = new Dictionary<string, ProvinceInfo>(StringComparer.Ordinal);
        foreach (var province in Provinces)
        {
            // Khóa URL chính là tên đã bỏ dấu, nối bằng gạch ngang.
            lookup[province.Key.Replace('-', ' ')] = province;
        }

        return lookup;
    }
}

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
