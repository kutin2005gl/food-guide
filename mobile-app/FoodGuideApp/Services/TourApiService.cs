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

    public Task<List<Tour>?> GetCachedToursAsync() =>
        JsonFileCache.LoadAsync<List<Tour>>(CacheFileName);

    public async Task<List<Tour>?> RefreshToursAsync()
    {
        try
        {
            if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
                return null;

            GuestSessionService.AttachTo(client);
            var tours = await client.GetFromJsonAsync<List<Tour>>("api/tour");
            // The list response also contains the detail text and ordered stops for each tour.
            if (tours is not null)
                await JsonFileCache.SaveAsync(CacheFileName, tours);

            return tours;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TOUR API] {ex.Message}");
            return null;
        }
    }
}
