namespace FoodGuideApp.Services;

public class AnalyticsService
{
    internal const string EventPath = "/api/analytics/event";
    internal const string LocationEventType = "location";

    private static Task SendEvent(
        string eventType,
        int? poiId = null,
        double? lat = null,
        double? lng = null,
        int? duration = null)
    {
        var createPayload = (string sessionId) => new
        {
            SessionId = sessionId,
            EventType = eventType,
            PoiId = poiId,
            Latitude = lat,
            Longitude = lng,
            DurationSeconds = duration
        };

        return eventType == LocationEventType
            ? TrackingEventQueue.SendOnceAsync(EventPath, createPayload)
            : TrackingEventQueue.EnqueueAsync(EventPath, createPayload);
    }

    public Task TrackLocation(double lat, double lng)
        => SendEvent(LocationEventType, null, lat, lng);

    public Task TrackEnterPoi(int poiId)
        => SendEvent("enter_poi", poiId);

    public Task TrackListen(int poiId, int durationSeconds)
        => SendEvent("listen", poiId, duration: durationSeconds);

    public Task TrackQrScan(int poiId)
        => SendEvent("qr_scan", poiId);
}
