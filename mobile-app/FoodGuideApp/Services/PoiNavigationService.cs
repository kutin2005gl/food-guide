using System.Net.Http.Json;
using FoodGuideApp.Models;

namespace FoodGuideApp.Services;

public static class PoiNavigationService
{
    public static async Task<Poi?> LoadPoiAsync(int poiId)
    {
        using var http = new HttpClient
        {
            BaseAddress = new Uri($"{AppConfig.BaseUrl}/"),
            Timeout = TimeSpan.FromSeconds(12)
        };
        http.DefaultRequestHeaders.Add("ngrok-skip-browser-warning", "true");
        GuestSessionService.AttachTo(http);

        using var response = await http.GetAsync($"api/poi/{poiId}");
        if (!response.IsSuccessStatusCode)
            return null;

        return await response.Content.ReadFromJsonAsync<Poi>();
    }

    internal static string GetPoiTextByLanguage(Poi poi, string language)
    {
        var texts = (poi.Translations ?? []).Where(t => !string.IsNullOrWhiteSpace(t.Text));
        var translation = texts.FirstOrDefault(t => string.Equals(t.Language?.Trim(), language, StringComparison.OrdinalIgnoreCase))
            ?? texts.FirstOrDefault(t => string.Equals(t.Language?.Trim(), "vi", StringComparison.OrdinalIgnoreCase))
            ?? texts.FirstOrDefault();
        return translation?.Text.Trim() ?? poi.Description?.Trim() ?? "";
    }

    internal static UriImageSource? CreateCachedImageSource(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return null;

        return new UriImageSource { Uri = uri, CachingEnabled = true, CacheValidity = TimeSpan.FromDays(7) };
    }
}
