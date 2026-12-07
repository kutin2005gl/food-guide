using Microsoft.Maui.Devices.Sensors;
using System.Diagnostics;

namespace FoodGuideApp.Services;

public sealed record ApproxLocation(double Latitude, double Longitude, bool IsProvince)
{
    public double DistanceToMeters(double latitude, double longitude) =>
        Location.CalculateDistance(Latitude, Longitude, latitude, longitude, DistanceUnits.Kilometers) * 1000;
}

public static class LocationProvider
{
    private const string EnabledKey = "use_my_location";
    private const string RequestedKey = "location_permission_requested";
    private static readonly TimeSpan MaxLastKnownAge = TimeSpan.FromMinutes(2);
    private static Task<ApproxLocation?>? deviceLocation;
    private static CancellationTokenSource? locationRequest;

    internal static event EventHandler? SettingChanged;

    public static bool IsEnabled
    {
        get => Preferences.Get(EnabledKey, true);
        internal set
        {
            if (value == IsEnabled)
                return;

            Preferences.Set(EnabledKey, value);
            ResetDeviceLocation();
            SettingChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    public static Task<ApproxLocation?> GetApproximateLocationAsync() =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (await CanUseDeviceLocationAsync())
            {
                var pending = deviceLocation ??= ReadDeviceLocationAsync();
                var location = await pending;
                if (location is not null && IsEnabled && pending == deviceLocation)
                    return location;
            }
            else
            {
                ResetDeviceLocation();
            }

            var province = Provinces.Selected;
            return province is null ? null : new ApproxLocation(province.Latitude, province.Longitude, true);
        });

    internal static bool IsGranted(PermissionStatus status) =>
        status is PermissionStatus.Granted or PermissionStatus.Limited;

    internal static async Task<bool> CanUseDeviceLocationAsync()
    {
        if (!IsEnabled)
            return false;

        try
        {
            return AreLocationServicesEnabled() &&
                IsGranted(await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>()) && IsEnabled;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LOCATION PERMISSION] {ex.Message}");
            return false;
        }
    }

    internal static async Task RequestPermissionAsync(bool retry)
    {
        if (!IsEnabled)
            return;

        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (!IsEnabled)
            return;

        if (IsGranted(status))
        {
            if (retry && !AreLocationServicesEnabled())
            {
#if ANDROID
                using var intent = new Android.Content.Intent(Android.Provider.Settings.ActionLocationSourceSettings);
                Platform.CurrentActivity?.StartActivity(intent);
#else
                AppInfo.ShowSettingsUI();
#endif
            }
            return;
        }

        if (retry && (status is PermissionStatus.Restricted or PermissionStatus.Disabled ||
            (Preferences.Get(RequestedKey, false) &&
             (!OperatingSystem.IsAndroid() || !Permissions.ShouldShowRationale<Permissions.LocationWhenInUse>()))))
        {
            AppInfo.ShowSettingsUI();
            return;
        }

        Preferences.Set(RequestedKey, true);
        await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
    }

    internal static void ResetDeviceLocation()
    {
        deviceLocation = null;
        locationRequest?.Cancel();
    }

    private static async Task<ApproxLocation?> ReadDeviceLocationAsync()
    {
        using var request = new CancellationTokenSource();
        locationRequest = request;
        try
        {
            var lastKnown = await Geolocation.Default.GetLastKnownLocationAsync().WaitAsync(request.Token);
            request.Token.ThrowIfCancellationRequested();
            var location = lastKnown;
            if (location is null || DateTimeOffset.UtcNow - location.Timestamp > MaxLastKnownAge)
            {
                // none, or a stale fix (can be hours old): ask for one fresh low-accuracy reading, keep the old one if it fails
                try
                {
                    location = await Geolocation.Default.GetLocationAsync(
                        new GeolocationRequest(GeolocationAccuracy.Low, TimeSpan.FromSeconds(12)), request.Token) ?? lastKnown;
                }
                catch (Exception ex) when (lastKnown is not null && !request.IsCancellationRequested)
                {
                    Debug.WriteLine($"[APPROX LOCATION] fresh fix failed, using last known: {ex.Message}");
                    location = lastKnown;
                }
            }
            return location is null ? null : new ApproxLocation(location.Latitude, location.Longitude, false);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[APPROX LOCATION] {ex.Message}");
            return null;
        }
        finally
        {
            if (locationRequest == request)
                locationRequest = null;
        }
    }

    private static bool AreLocationServicesEnabled()
    {
#if ANDROID
        var context = Android.App.Application.Context;
        var manager = (Android.Locations.LocationManager?)context.GetSystemService(Android.Content.Context.LocationService);
        return manager is not null && (OperatingSystem.IsAndroidVersionAtLeast(28)
            ? manager.IsLocationEnabled
            : manager.IsProviderEnabled(Android.Locations.LocationManager.GpsProvider) ||
              manager.IsProviderEnabled(Android.Locations.LocationManager.NetworkProvider));
#else
        return true;
#endif
    }
}
