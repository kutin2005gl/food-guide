using System.Diagnostics;
using System.Globalization;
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

    public async Task<List<Tour>?> RefreshToursAsync(string language, CancellationToken cancellationToken = default,
        ApproxLocation? location = null)
    {
        try
        {
            if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
                return null;

            GuestSessionService.AttachTo(client);
            var url = $"api/tour?lang={Uri.EscapeDataString(language)}";
            if (location is not null)
                url += string.Create(CultureInfo.InvariantCulture, $"&lat={location.Latitude}&lng={location.Longitude}");

            var tours = await client.GetFromJsonAsync<List<Tour>>(url, cancellationToken);
            if (tours is null || cancellationToken.IsCancellationRequested)
                return null;

            foreach (var tour in tours)
                tour.ContentLanguage = language;

            // The offline list uses the default tour order and has no location-dependent fields.
            var cacheTours = tours.Any(tour => tour.DistanceGroup is not null)
                ? tours.OrderBy(tour => tour.Id).ToList()
                : tours;
            await JsonFileCache.SaveAsync(GetCacheFileName(language), CreateSnapshot(cacheTours, useSource: false));
            if (language != "vi")
            {
                // Keep a Vietnamese snapshot for languages the device has never downloaded.
                await JsonFileCache.SaveAsync(CacheFileName, CreateSnapshot(cacheTours, useSource: true));
            }

            return tours;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TOUR API] {ex.Message}");
            return null;
        }
    }

    private static List<Tour> CreateSnapshot(IEnumerable<Tour> tours, bool useSource) => tours.Select(tour => new Tour
    {
        Id = tour.Id,
        Name = useSource ? tour.SourceName ?? tour.Name : tour.Name,
        Description = useSource ? tour.SourceDescription ?? tour.Description : tour.Description,
        SourceName = useSource ? null : tour.SourceName,
        SourceDescription = useSource ? null : tour.SourceDescription,
        Pois = tour.Pois,
        Translations = tour.Translations
    }).ToList();

    private static string GetCacheFileName(string language) => language == "vi"
        ? CacheFileName
        : $"tour-cache-{Uri.EscapeDataString(language)}.json";
}
