namespace FoodGuideApp.Services;

// Công dụng: service dự phòng cho platform không hỗ trợ Android ForegroundService.
public class NullForegroundTrackingService : IForegroundTrackingService
{
    public bool IsRunning => false;
    public Microsoft.Maui.Devices.Sensors.Location? LatestLocation => null;

    public void Start()
    {
    }

    public void Stop()
    {
    }
}
