using Microsoft.Maui.Storage;

namespace FoodGuideApp.Services;

public static class LanguageManager
{
    public static string CurrentLanguage =>
        Preferences.Get("app_language", "vi");

    public static string GetLanguageName(string language) => language switch
    {
        "vi" => "Tiếng Việt",
        "en" => "English",
        "zh" => "中文",
        "ko" => "한국어",
        "ja" => "日本語",
        "fr" => "Français",
        _ => language.ToUpperInvariant()
    };

    public static string Get(
        string vi,
        string en,
        string zh,
        string ko,
        string ja,
        string fr)
    {
        return CurrentLanguage switch
        {
            "en" => en,
            "zh" => zh,
            "ko" => ko,
            "ja" => ja,
            "fr" => fr,
            _ => vi
        };
    }
}
