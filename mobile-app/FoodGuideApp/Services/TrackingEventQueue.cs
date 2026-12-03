using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;

namespace FoodGuideApp.Services;

internal static class TrackingEventQueue
{
    private const int Capacity = 64;
    private const string FileName = "pending-tracking-events.json";
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private static readonly SemaphoreSlim Gate = new(1);
    private static readonly List<PendingEvent> Pending = [];
    private static bool loaded;
    private static bool draining;

    public static Task SendOnceAsync<T>(string path, Func<string, T> createPayload) => Task.Run(async () =>
    {
        try
        {
            await SendAsync(CreateEvent(path, createPayload));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TRACKING SEND] {path}: {ex.Message}");
        }
    });

    public static Task EnqueueAsync<T>(string path, Func<string, T> createPayload) => Task.Run(async () =>
    {
        try
        {
            var item = CreateEvent(path, createPayload);

            await Gate.WaitAsync();
            try
            {
                if (!loaded)
                {
                    var saved = await JsonFileCache.LoadAsync<List<PendingEvent>>(FileName);
                    if (saved is not null)
                        Pending.AddRange(saved.Where(entry => !IsQueuedLocation(entry)).TakeLast(Capacity));
                    loaded = true;
                }

                if (Pending.Count == Capacity)
                    Pending.RemoveAt(0);
                Pending.Add(item);
                await JsonFileCache.SaveAsync(FileName, Pending);

                if (draining)
                    return;
                draining = true;
            }
            finally
            {
                Gate.Release();
            }

            await DrainAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TRACKING QUEUE] {ex.Message}");
        }
    });

    private static PendingEvent CreateEvent<T>(string path, Func<string, T> createPayload)
    {
        var sessionId = GuestSessionService.GetOrCreateSessionId();
        return new PendingEvent(path, sessionId, JsonSerializer.Serialize(createPayload(sessionId)));
    }

    private static bool IsQueuedLocation(PendingEvent item)
    {
        if (item.Path != AnalyticsService.EventPath)
            return false;

        try
        {
            using var payload = JsonDocument.Parse(item.Json);
            return payload.RootElement.ValueKind == JsonValueKind.Object
                && payload.RootElement.TryGetProperty("EventType", out var eventType)
                && eventType.ValueKind == JsonValueKind.String
                && eventType.ValueEquals(AnalyticsService.LocationEventType);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static async Task DrainAsync()
    {
        var failed = new HashSet<PendingEvent>();
        var unavailablePaths = new HashSet<string>();

        while (true)
        {
            PendingEvent? item;
            await Gate.WaitAsync();
            try
            {
                failed.IntersectWith(Pending);
                item = Pending.Find(entry => !failed.Contains(entry) && !unavailablePaths.Contains(entry.Path));
                if (item is null)
                {
                    draining = false;
                    return;
                }
            }
            finally
            {
                Gate.Release();
            }

            var status = await SendAsync(item);
            if (status is null or HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests || (int)status >= 500)
            {
                unavailablePaths.Add(item.Path);
                continue;
            }

            if ((int)status is < 200 or >= 300)
            {
                // Keep this event for later and allow the remaining events through.
                failed.Add(item);
                continue;
            }

            await Gate.WaitAsync();
            try
            {
                Pending.Remove(item);
                await JsonFileCache.SaveAsync(FileName, Pending);
            }
            finally
            {
                Gate.Release();
            }
        }
    }

    private static async Task<HttpStatusCode?> SendAsync(PendingEvent item)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, AppConfig.BaseUrl + item.Path)
            {
                Content = new StringContent(item.Json, Encoding.UTF8, "application/json")
            };
            request.Headers.Add(AppConfig.GuestSessionHeader, item.SessionId);
            request.Headers.Add("ngrok-skip-browser-warning", "true");
            using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            return response.StatusCode;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TRACKING SEND] {item.Path}: {ex.Message}");
            return null;
        }
    }

    private sealed class PendingEvent(string path, string sessionId, string json)
    {
        public string Path { get; } = path;
        public string SessionId { get; } = sessionId;
        public string Json { get; } = json;
    }
}
