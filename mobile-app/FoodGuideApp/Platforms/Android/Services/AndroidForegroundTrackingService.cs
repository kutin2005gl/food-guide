#if ANDROID
using Android.App;
using Android.Content;
using Android.OS;
using SensorLocation = Microsoft.Maui.Devices.Sensors.Location;

namespace FoodGuideApp.Services;

// Công dụng: bật/tắt Android ForegroundService khi người dùng chủ động theo dõi GPS.
public class AndroidForegroundTrackingService : IForegroundTrackingService
{
    private volatile SensorLocation? latestLocation;

    public bool IsRunning { get; private set; }
    public SensorLocation? LatestLocation => latestLocation;

    internal void UpdateLocation(Android.Locations.Location location)
    {
        if (IsRunning)
        {
            latestLocation = new SensorLocation(location.Latitude, location.Longitude,
                DateTimeOffset.FromUnixTimeMilliseconds(location.Time));
        }
    }

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        var context = Android.App.Application.Context;
        var intent = new Intent(context, typeof(FoodGuideForegroundService));

        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            context.StartForegroundService(intent);
        }
        else
        {
            context.StartService(intent);
        }

        IsRunning = true;
    }

    public void Stop()
    {
        if (!IsRunning)
        {
            return;
        }

        var context = Android.App.Application.Context;
        var intent = new Intent(context, typeof(FoodGuideForegroundService));
        IsRunning = false;
        latestLocation = null;
        context.StopService(intent);
    }
}
#endif
