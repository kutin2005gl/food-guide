using FoodGuide.Shared;
using System.Net.Http.Json;
using WebAdmin.Services;

namespace WebAdmin.Components.Shared;

/// <summary>POI như trang Nội dung thuyết minh và Audio cần: tên, vị trí trong cây khu ▸ quán và các bản dịch hiện có.</summary>
public sealed class ContentPoi
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Province { get; set; }
    public string? Address { get; set; }
    public bool? IsVerified { get; set; }
    public int? ParentPoiId { get; set; }
    public string? ParentName { get; set; }
    public int ChildCount { get; set; }
    public List<ContentTranslation> Translations { get; set; } = [];

    /// <summary>Bản dịch của một ngôn ngữ (so khớp không phân biệt hoa thường/khoảng trắng); null nếu chưa có nội dung.</summary>
    public ContentTranslation? TextOf(string language) =>
        Translations.FirstOrDefault(t => Same(t.Language, language) && !string.IsNullOrWhiteSpace(t.Text));

    public bool HasVietnamese => TextOf("vi") != null;

    /// <summary>Số ngôn ngữ (trong danh sách đang hỗ trợ) đã có nội dung.</summary>
    public int LanguagesWithText(IEnumerable<string> languages) => languages.Count(l => TextOf(l) != null);

    public ContentState StateOf(IReadOnlyCollection<string> languages)
    {
        if (!HasVietnamese)
        {
            return ContentState.NoText;
        }

        return LanguagesWithText(languages) >= languages.Count ? ContentState.Full : ContentState.Partial;
    }

    private static bool Same(string a, string b) => string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
}

public sealed class ContentTranslation
{
    public string Language { get; set; } = "";
    public string Text { get; set; } = "";
}

public sealed class ContentLanguage
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

/// <summary>Chưa có bài = chưa có bản tiếng Việt; Partial = có bản gốc nhưng thiếu ngôn ngữ; Full = đủ mọi ngôn ngữ đang hỗ trợ.</summary>
public enum ContentState
{
    NoText,
    Partial,
    Full
}

public static class ContentApi
{
    /// <summary>GET /api/Poi: API đã thu hẹp theo quyền (Staff chỉ nhận khu được giao và các quán của khu đó).</summary>
    public static async Task<List<ContentPoi>> LoadPoisAsync(HttpClient http) =>
        await http.GetFromJsonAsync<List<ContentPoi>>("/api/Poi") ?? [];

    /// <summary>Ngôn ngữ đang hỗ trợ, tiếng Việt đứng đầu. Lỗi thì trả về chỉ tiếng Việt để trang vẫn dùng được.</summary>
    public static async Task<List<ContentLanguage>> LoadLanguagesAsync(HttpClient http)
    {
        try
        {
            var all = await http.GetFromJsonAsync<List<ContentLanguage>>("/api/Language") ?? [];
            var ordered = all.OrderBy(l => l.Code == "vi" ? 0 : 1).ThenBy(l => l.Id).ToList();
            if (ordered.Count > 0)
            {
                return ordered;
            }
        }
        catch (Exception)
        {
            // Dùng danh sách mặc định bên dưới.
        }

        return [new ContentLanguage { Code = "vi", Name = "Tiếng Việt" }];
    }

    /// <summary>"Miền Nam › TP. Hồ Chí Minh › Vĩnh Khánh": miền, tỉnh và khu chứa điểm (nếu là quán).</summary>
    public static string Breadcrumb(ContentPoi poi)
    {
        var province = RegionCatalog.Resolve(poi.Province);
        var parts = new List<string>();
        if (province.Region != Region.Unknown)
        {
            parts.Add(RegionCatalog.RegionName(province.Region));
        }

        parts.Add(province.Name);
        if (!string.IsNullOrWhiteSpace(poi.ParentName))
        {
            parts.Add(poi.ParentName);
        }

        return string.Join(" › ", parts);
    }

    /// <summary>Phân loại một điểm cho thanh miền/tỉnh: xanh = đủ ngôn ngữ, cam = thiếu bản dịch, xám = chưa có bài.</summary>
    public static RegionMetric MetricOf(ContentPoi poi, IReadOnlyCollection<string> languages) => poi.StateOf(languages) switch
    {
        ContentState.Full => RegionMetric.First,
        ContentState.Partial => RegionMetric.Second,
        _ => RegionMetric.Other
    };
}
