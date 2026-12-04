using FoodGuideApp.Services;

namespace FoodGuideApp;

public partial class App : Application
{
    // Link nhận được trước khi App sẵn sàng (khởi động nguội) được giữ ở đây.
    private static Uri? _pendingUri;

    private readonly IServiceProvider services;
    private readonly TaskCompletionSource<AppShell> shellReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly UsageTrackingService _usageTrackingService = new();

    public App(IServiceProvider services)
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light;
        this.services = services;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var splash = new SplashPage();
        var window = new Window(splash);
        splash.Loaded += Start;
        return window;

        void Start(object? sender, EventArgs args)
        {
            splash.Loaded -= Start;
            splash.Dispatcher.Dispatch(() => OpenShell(window));
        }
    }

    private void OpenShell(Window window)
    {
        // Tạo mã phiên trước khi các trang bắt đầu tải dữ liệu song song.
        _ = GuestSessionService.GetOrCreateSessionId();
        var shell = services.GetRequiredService<AppShell>();
        shell.Loaded += OnShellLoaded;
        window.Page = shell;
        _ = _usageTrackingService.TrackAppOpenAsync();
        _ = HandleInitialUriAsync();

        void OnShellLoaded(object? sender, EventArgs args)
        {
            shell.Loaded -= OnShellLoaded;
            shellReady.TrySetResult(shell);
        }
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
            var poi = await PoiNavigationService.LoadPoiAsync(poiId);
            if (poi is null)
            {
                return;
            }

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var shell = await shellReady.Task;
                await shell.GoToAsync("//pois");
                Preferences.Set("highlight_poi_id", poi.Id);
                await shell.Navigation.PushAsync(new PoiInfoPage(poi));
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
