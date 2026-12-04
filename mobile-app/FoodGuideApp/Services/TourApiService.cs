using System.Diagnostics;
using System.Net.Http.Json;
using FoodGuideApp.Models;
using Microsoft.Maui.Networking;

namespace FoodGuideApp.Services;

public class TourApiService
{
    private const string CacheFileName = "tour-cache.json";

    private readonly HttpClient client = new()
    {
        BaseAddress = new Uri($"{AppConfig.BaseUrl}/"),
        Timeout = TimeSpan.FromSeconds(12)
    };

    public TourApiService()
    {
        client.DefaultRequestHeaders.Add("ngrok-skip-browser-warning", "true");
    }

    public async Task<List<Tour>?> GetCachedToursAsync(string language)
    {
        var tours = await JsonFileCache.LoadAsync<List<Tour>>(GetCacheFileName(language));
        if (tours is null && language != "vi")
            return await JsonFileCache.LoadAsync<List<Tour>>(CacheFileName);

        if (tours is not null)
            foreach (var tour in tours)
                tour.ContentLanguage = language;

        return tours;
    }

    public async Task<List<Tour>?> RefreshToursAsync(string language, CancellationToken cancellationToken = default)
    {
        try
        {
            if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
                return null;

            GuestSessionService.AttachTo(client);
            var tours = await client.GetFromJsonAsync<List<Tour>>($"api/tour?lang={Uri.EscapeDataString(language)}", cancellationToken);
            if (tours is null || cancellationToken.IsCancellationRequested)
                return null;

            foreach (var tour in tours)
                tour.ContentLanguage = language;

            await JsonFileCache.SaveAsync(GetCacheFileName(language), tours);
            if (language != "vi")
            {
                // Keep a Vietnamese snapshot for languages the device has never downloaded.
                var sourceTours = tours.Select(tour => new Tour
                {
                    Id = tour.Id,
                    Name = tour.SourceName ?? tour.Name,
                    Description = tour.SourceDescription ?? tour.Description,
                    Pois = tour.Pois,
                    Translations = tour.Translations
                }).ToList();
                await JsonFileCache.SaveAsync(CacheFileName, sourceTours);
            }

            return tours;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TOUR API] {ex.Message}");
            return null;
        }
    }

    private static string GetCacheFileName(string language) => language == "vi"
        ? CacheFileName
        : $"tour-cache-{Uri.EscapeDataString(language)}.json";
}
