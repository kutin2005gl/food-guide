namespace FoodGuideApp.Services;

internal readonly record struct GeofenceSettings(double? CustomRadius)
{
    public const double MinimumRadius = 10;
    public const double MaximumRadius = 200;
    public const double DefaultRadius = 30;

    private const string RadiusKey = "geofence_radius";
    private const string CustomModeKey = "geofence_custom_radius_enabled";

    public static GeofenceSettings Load() => new(
        Preferences.Get(CustomModeKey, false) ? LoadSavedRadius() : null);

    public static double LoadSavedRadius()
    {
        double radius = Preferences.Get(RadiusKey, DefaultRadius);
        return IsValidRadius(radius) ? radius : DefaultRadius;
    }

    public static void Save(double? customRadius)
    {
        if (customRadius is double radius)
            Preferences.Set(RadiusKey, radius);

        Preferences.Set(CustomModeKey, customRadius.HasValue);
    }

    public static bool IsValidRadius(double radius) => radius is >= MinimumRadius and <= MaximumRadius;

    public double EffectiveRadius(double poiRadius) =>
        CustomRadius ?? (double.IsFinite(poiRadius) && poiRadius > 0 ? poiRadius : DefaultRadius);

    public double EffectiveNearRadius(double poiRadius, double poiNearRadius) =>
        poiNearRadius > 0 ? poiNearRadius : EffectiveRadius(poiRadius) + 50;
}
