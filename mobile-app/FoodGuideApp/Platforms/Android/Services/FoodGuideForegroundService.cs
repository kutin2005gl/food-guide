#if ANDROID
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Locations;
using Android.OS;
using Android.Util;
using NativeLocation = Android.Locations.Location;

namespace FoodGuideApp.Services;

[Service(
    Name = "com.companyname.foodguideapp.FoodGuideForegroundService",
    Exported = false,
    ForegroundServiceType = ForegroundService.TypeLocation)]
public class FoodGuideForegroundService : Service, ILocationListener
{
    private const int NotificationId = 1001;
    private const string ChannelId = "foodguide_tracking";
    private const string ChannelName = "Theo dõi vị trí FoodGuide";
    private LocationManager? locationManager;
    private AndroidForegroundTrackingService? tracking;

    public override IBinder? OnBind(Intent? intent) => null;

    // Công dụng: tạo notification channel cần thiết cho Android 8+ trước khi chạy foreground service.
    public override void OnCreate()
    {
        base.OnCreate();
        EnsureNotificationChannel();
        tracking = IPlatformApplication.Current?.Services.GetRequiredService<AndroidForegroundTrackingService>();
        locationManager = GetSystemService(LocationService) as LocationManager;
    }

    // Công dụng: hiển thị notification cố định để phiên theo dõi GPS foreground ít bị hệ điều hành dừng.
    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        StartForeground(NotificationId, BuildNotification());
        if (tracking?.IsRunning != true)
        {
            StopSelf();
            return StartCommandResult.NotSticky;
        }

        if (locationManager != null)
        {
            locationManager.RemoveUpdates(this);
            bool canUseGps = CheckCallingOrSelfPermission(Android.Manifest.Permission.AccessFineLocation) == Permission.Granted;
            if (canUseGps)
            {
                SubscribeToLocation(LocationManager.GpsProvider);
            }
            SubscribeToLocation(LocationManager.NetworkProvider);
        }

        return StartCommandResult.NotSticky;
    }

    private void SubscribeToLocation(string provider)
    {
        try
        {
            locationManager?.RequestLocationUpdates(provider, 2000, 0, this);
        }
        catch (Exception ex) when (ex is Java.Lang.IllegalArgumentException or Java.Lang.SecurityException)
        {
            Log.Warn("FoodGuideTracking", ex.Message);
        }
    }

    public void OnLocationChanged(NativeLocation location)
    {
        // Ưu tiên GPS khi có vị trí mới, kể cả khi nhà cung cấp mạng trả về sau.
        if (location.Provider == LocationManager.GpsProvider)
        {
            lastGpsLocationTime = SystemClock.ElapsedRealtime();
        }
        else if (lastGpsLocationTime is long lastGps && SystemClock.ElapsedRealtime() - lastGps < 10000)
        {
            return;
        }

        tracking?.UpdateLocation(location);
    }

    private long? lastGpsLocationTime;

    public void OnProviderEnabled(string provider) { }

    public void OnProviderDisabled(string provider)
    {
        if (provider == LocationManager.GpsProvider)
            lastGpsLocationTime = null;
    }

    public void OnStatusChanged(string? provider, Availability status, Bundle? extras) { }

    public override void OnDestroy()
    {
        locationManager?.RemoveUpdates(this);
        base.OnDestroy();
    }

    // Công dụng: tạo notification nhẹ, không phát âm, dùng để báo app đang theo dõi vị trí.
    private Notification BuildNotification()
    {
        var launchIntent = PackageManager?.GetLaunchIntentForPackage(PackageName ?? string.Empty);
        var pendingIntent = launchIntent == null
            ? null
            : PendingIntent.GetActivity(
                this,
                0,
                launchIntent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var builder = Build.VERSION.SdkInt >= BuildVersionCodes.O
            ? new Notification.Builder(this, ChannelId)
            : new Notification.Builder(this);

        builder
            .SetContentTitle("Đang theo dõi vị trí để thuyết minh")
            .SetSmallIcon(global::FoodGuideApp.Resource.Mipmap.appicon)
            .SetOngoing(true)
            .SetOnlyAlertOnce(true)
            .SetCategory(Notification.CategoryService);

        if (pendingIntent != null)
        {
            builder.SetContentIntent(pendingIntent);
        }

        return builder.Build();
    }

    // Công dụng: đảm bảo Android 8+ có notification channel mức thấp cho foreground tracking.
    private void EnsureNotificationChannel()
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.O)
        {
            return;
        }

        var notificationManager = GetSystemService(NotificationService) as NotificationManager;
        if (notificationManager == null)
        {
            return;
        }

        var channel = new NotificationChannel(ChannelId, ChannelName, NotificationImportance.Low)
        {
            Description = "Thông báo khi FoodGuide đang theo dõi vị trí để kích hoạt thuyết minh."
        };

        notificationManager.CreateNotificationChannel(channel);
    }
}
#endif
