using System.Text.Json.Serialization;
using FoodGuideApp.Services;
using System.Globalization;

namespace FoodGuideApp.Models;

public class Tour
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string? SourceName { get; set; }
    public string? SourceDescription { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? DistanceMeters { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DistanceGroup { get; set; }

    public List<TourPoiItem> Pois { get; set; } = new();
    public List<TourTranslation> Translations { get; set; } = new();

    [JsonIgnore]
    public string ContentLanguage { get; set; } = "vi";

    [JsonIgnore]
    public bool HasDistance => DistanceMeters.HasValue;

    [JsonIgnore]
    public string DisplayDistance
    {
        get
        {
            var culture = CultureInfo.GetCultureInfo(LanguageManager.Get("vi-VN", "en-US", "zh-CN", "ko-KR", "ja-JP", "fr-FR"));
            return DistanceMeters switch
            {
                >= 1000 => string.Create(culture, $"{DistanceMeters / 1000:0.0} km"),
                double meters => string.Create(culture, $"{meters:0} m"),
                _ => ""
            };
        }
    }

    [JsonIgnore]
    public string DisplayName
    {
        get
        {
            var language = LanguageManager.CurrentLanguage;
            var translation = GetCachedTranslation(language);
            if (!string.IsNullOrWhiteSpace(translation?.Name))
                return translation.Name;

            return language == ContentLanguage ? Name : SourceName ?? Name;
        }
    }

    [JsonIgnore]
    public string DisplayDescription
    {
        get
        {
            var language = LanguageManager.CurrentLanguage;
            var translation = GetCachedTranslation(language);
            if (!string.IsNullOrWhiteSpace(translation?.Description))
                return translation.Description;

            return language == ContentLanguage ? Description : SourceDescription ?? Description;
        }
    }

    private TourTranslation? GetCachedTranslation(string language) => Translations?.FirstOrDefault(t =>
        string.Equals(t.Language?.Trim(), language, StringComparison.OrdinalIgnoreCase));

    [JsonIgnore]
    public string DisplayPoiCount
    {
        get
        {
            int count = Pois?.Count ?? 0;

            return LanguageManager.Get(
                $"{count} điểm dừng",
                $"Number of places: {count}",
                $"景点数量: {count}",
                $"장소 수: {count}",
                $"スポット数: {count}",
                $"Nombre de lieux : {count}"
            );
        }
    }
}
