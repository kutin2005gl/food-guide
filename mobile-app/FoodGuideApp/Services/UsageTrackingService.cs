namespace FoodGuideApp.Services;

public class UsageTrackingService
{
    public Task TrackAppOpenAsync() => TrackEventAsync("app_open", "mobile");

    public Task TrackQrScanAsync(int poiId) => TrackEventAsync("qr_scan", poiId.ToString());

    private static Task TrackEventAsync(string eventType, string? eventValue)
        => TrackingEventQueue.EnqueueAsync("/api/usage/events", _ => new { eventType, eventValue });
}
