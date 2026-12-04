using System.Text.Json.Serialization;
using FoodGuideApp.Services;

namespace FoodGuideApp.Models;

public class Tour
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string? SourceName { get; set; }
    public string? SourceDescription { get; set; }

    public List<TourPoiItem> Pois { get; set; } = new();
    public List<TourTranslation> Translations { get; set; } = new();

    [JsonIgnore]
    public string ContentLanguage { get; set; } = "vi";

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
