using System.Globalization;
using System.Text;

namespace WebAPI.Services;

/// <summary>
/// So khớp tên tỉnh/thành khoan dung (bỏ dấu, bỏ tiền tố "Thành phố"/"Tỉnh"/"TP.", gộp khoảng trắng, nhận vài tên cũ).
/// Cùng quy tắc với <c>RegionCatalog</c> bên WebAdmin; WebAPI không tham chiếu WebAdmin nên giữ bản riêng ở đây.
/// </summary>
public static class ProvinceName
{
    private static readonly string[] Prefixes = ["thanh pho ", "tinh ", "tp "];

    // Tên cũ/biệt danh phổ biến → tên chuẩn (đã gấp dấu).
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
    {
        ["hoi an"] = "da nang hoi an",
        ["da nang"] = "da nang hoi an",
        ["quang nam"] = "da nang hoi an",
        ["thua thien hue"] = "hue",
        ["sai gon"] = "ho chi minh",
        ["tp hcm"] = "ho chi minh",
        ["hcm"] = "ho chi minh",
        ["tphcm"] = "ho chi minh",
        ["ba ria vung tau"] = "ho chi minh",
        ["binh duong"] = "ho chi minh",
        ["dac lac"] = "dak lak",
    };

    /// <summary>Khóa so sánh của một tên tỉnh; chuỗi rỗng nghĩa là chưa rõ tỉnh.</summary>
    public static string Key(string? province)
    {
        var folded = Fold(province);
        foreach (var prefix in Prefixes)
        {
            if (folded.StartsWith(prefix, StringComparison.Ordinal))
            {
                folded = folded[prefix.Length..];
                break;
            }
        }

        return Aliases.GetValueOrDefault(folded, folded);
    }

    private static string Fold(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        var builder = new StringBuilder(text.Length);
        var lastWasSpace = false;
        foreach (var ch in text.Trim().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var c = ch switch
            {
                'đ' or 'Đ' => 'd',
                '.' or ',' or '-' or '·' => ' ',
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
}
