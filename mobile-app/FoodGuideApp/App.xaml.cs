using FoodGuideApp.Services;

namespace FoodGuideApp;

public partial class App : Application
{
    // Link nhận được trước khi App sẵn sàng (khởi động nguội) được giữ ở đây.
    private static Uri? _pendingUri;

    private readonly AppShell _shell;
    private readonly UsageTrackingService _usageTrackingService = new();

    public App(IServiceProvider services)
    {
        InitializeComponent();
        // Tạo mã phiên trước khi các trang bắt đầu tải dữ liệu song song.
        _ = GuestSessionService.GetOrCreateSessionId();
        _shell = services.GetRequiredService<AppShell>();
        MainPage = _shell;
        _ = _usageTrackingService.TrackAppOpenAsync();
        _ = HandleInitialUriAsync();
    }

    protected override async void OnAppLinkRequestReceived(Uri uri)
    {
        base.OnAppLinkRequestReceived(uri);
        await HandlePoiLinkAsync(uri);
    }

    // Công dụng: Android gọi khi activity nhận intent foodguide://poi/{id}.
    public static void DispatchLink(Uri uri)
    {
        if (Current is App app)
        {
            _ = app.HandlePoiLinkAsync(uri);
        }
        else
        {
            _pendingUri = uri;
        }
    }

    private async Task HandleInitialUriAsync()
    {
        var uri = _pendingUri;
        _pendingUri = null;
        if (uri == null)
        {
            return;
        }

        // Chờ Shell hiện trang đầu tiên rồi mới điều hướng.
        for (var i = 0; i < 50 && _shell.CurrentPage == null; i++)
        {
            await Task.Delay(100);
        }

        await HandlePoiLinkAsync(uri);
    }

    private async Task HandlePoiLinkAsync(Uri uri)
    {
        if (!TryParsePoiId(uri, out var poiId))
        {
            return;
        }

        try
        {
            var loaded = await PoiNavigationService.LoadPoiToPreferencesAsync(poiId);
            if (!loaded)
            {
                return;
            }

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await _shell.GoToAsync("//pois");
                await _shell.Navigation.PushAsync(new PoiInfoPage());
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DEEPLINK] {ex.Message}");
        }
    }

    private static bool TryParsePoiId(Uri uri, out int poiId)
    {
        poiId = 0;

        return uri.Scheme.Equals("foodguide", StringComparison.OrdinalIgnoreCase)
            && uri.Host.Equals("poi", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(uri.AbsolutePath.Trim('/'), out poiId);
    }
}
