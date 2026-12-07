using CoreLocation;
using SensorLocation = Microsoft.Maui.Devices.Sensors.Location;

namespace FoodGuideApp.Services;

public class IosLocationTrackingService : IForegroundTrackingService
{
    private CLLocationManager? manager;
    private volatile SensorLocation? latestLocation;

    public bool IsRunning => manager != null;
    public SensorLocation? LatestLocation => latestLocation;

    public void Start()
    {
        if (manager != null)
            return;

        manager = new CLLocationManager
        {
            DesiredAccuracy = CLLocation.AccuracyBest,
            AllowsBackgroundLocationUpdates = true,
            PausesLocationUpdatesAutomatically = false,
            ShowsBackgroundLocationIndicator = true
        };
        manager.LocationsUpdated += OnLocationsUpdated;

        if (manager.AuthorizationStatus == CLAuthorizationStatus.AuthorizedWhenInUse)
            manager.RequestAlwaysAuthorization();

        manager.StartUpdatingLocation();
    }

    public void Stop()
    {
        if (manager == null)
            return;

        manager.StopUpdatingLocation();
        manager.LocationsUpdated -= OnLocationsUpdated;
        manager.Dispose();
        manager = null;
        latestLocation = null;
    }

    private void OnLocationsUpdated(object? sender, CLLocationsUpdatedEventArgs e)
    {
        var location = e.Locations.LastOrDefault();
        if (location != null && location.HorizontalAccuracy >= 0)
        {
            latestLocation = new SensorLocation(location.Coordinate.Latitude, location.Coordinate.Longitude,
                (DateTime)location.Timestamp);
        }
    }
}
