using System.Net.Http.Json;
using FoodGuideApp.Models;

namespace FoodGuideApp.Services;

public class TourApiService
{
    private readonly HttpClient client = new()
    {
        BaseAddress = new Uri($"{AppConfig.BaseUrl}/"),
        Timeout = TimeSpan.FromSeconds(12)
    };

    public TourApiService()
    {
        client.DefaultRequestHeaders.Add("ngrok-skip-browser-warning", "true");
    }

    public async Task<List<Tour>> GetToursAsync()
    {
        GuestSessionService.AttachTo(client);
        return await client.GetFromJsonAsync<List<Tour>>("api/tour") ?? [];
    }
}
