using FoodGuideApp.Models;
using FoodGuideApp.Services;
using Microsoft.Maui.Devices.Sensors;

namespace FoodGuideApp;

public partial class TourDetailPage : ContentPage
{
    private readonly Tour tour;
    private readonly PoiService poiService = new();
    private Dictionary<int, Poi> places = [];
    private bool loading;
    private bool routeLoaded;
    private TourPoiDisplayItem? selectedStop;

    public TourDetailPage(Tour tour)
    {
        InitializeComponent();
        this.tour = tour;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        tourNameLabel.Text = Title = tour.DisplayName;
        tourDescriptionLabel.Text = tour.DisplayDescription;
        tourDescriptionLabel.IsVisible = !string.IsNullOrWhiteSpace(tourDescriptionLabel.Text);
        estimateLabel.Text = LanguageManager.Get("LỘ TRÌNH ƯỚC LƯỢNG", "ESTIMATED ROUTE", "估算路线",
            "예상 경로", "推定ルート", "ITINÉRAIRE ESTIMÉ");
        poiSectionTitleLabel.Text = LanguageManager.Get("Danh sách điểm dừng", "Stops", "停靠点",
            "정류장 목록", "立ち寄り先", "Étapes");
        routeErrorTitle.Text = LanguageManager.Get("Không tải được lộ trình", "Route unavailable",
            "无法加载路线", "경로를 불러올 수 없습니다", "ルートを読み込めません", "Itinéraire indisponible");
        retryRouteButton.Text = LanguageManager.Get("Thử lại", "Retry", "重试", "다시 시도", "再試行", "Réessayer");
        emptyStopsLabel.Text = LanguageManager.Get("Tour chưa có điểm dừng.", "This tour has no stops.", "此路线暂无停靠点。",
            "이 투어에는 정류장이 없습니다.", "このツアーに立ち寄り先はありません。", "Ce circuit ne comporte aucune étape.");
        if (!routeLoaded)
            await LoadRouteAsync();
    }

    private async Task LoadRouteAsync()
    {
        if (loading)
            return;

        var stops = (tour.Pois ?? []).OrderBy(stop => stop.Order).ToList();
        stopCountStamp.IsVisible = stops.Count > 0;
        stopCountLabel.Text = LanguageManager.Get(
            $"{stops.Count} ĐIỂM DỪNG", $"{stops.Count} STOPS", $"{stops.Count} 个停靠点",
            $"{stops.Count}개 정류장", $"{stops.Count} か所", $"{stops.Count} ÉTAPES");
        emptyStopsLabel.IsVisible = stops.Count == 0;
        ShowStops(stops);
        if (stops.Count == 0)
            return;

        loading = routeLoading.IsVisible = routeLoading.IsRunning = true;
        routeErrorCard.IsVisible = false;
        try
        {
            var pois = await poiService.GetPoisAsync();
            places = pois.DistinctBy(poi => poi.Id).ToDictionary(poi => poi.Id);
            ShowStops(stops);
            var points = stops.Where(stop => TryGetPosition(stop.PoiId, out _)).Select(stop =>
            {
                var poi = places[stop.PoiId];
                return new PlaceMapPoint(stop.Order, stop.Name, poi.Latitude, poi.Longitude);
            }).ToArray();

            if (points.Length > 0)
                tourMap.Source = PlaceMap.Create(points, numbered: true);
            tourMapCard.IsVisible = points.Length > 0;
            estimateLabel.IsVisible = points.Length > 1;
            routeLoaded = !poiService.LastLoadFailed && points.Length == stops.Count;
            routeErrorCard.IsVisible = !routeLoaded;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TOUR MAP] {ex.Message}");
            routeErrorCard.IsVisible = true;
        }
        finally
        {
            routeErrorLabel.Text = LanguageManager.Get(
                "Không tải được đủ vị trí của các điểm dừng. Kiểm tra kết nối rồi thử lại.",
                "Some stop locations could not be loaded. Check your connection and try again.",
                "部分停靠点的位置无法加载。请检查连接后重试。",
                "일부 정류장 위치를 불러오지 못했습니다. 연결을 확인한 후 다시 시도하세요.",
                "一部の立ち寄り先を読み込めませんでした。接続を確認して再試行してください。",
                "Certaines étapes n’ont pas pu être chargées. Vérifiez votre connexion et réessayez.");
            loading = routeLoading.IsVisible = routeLoading.IsRunning = false;
        }
    }

    private void ShowStops(IReadOnlyList<TourPoiItem> stops)
    {
        var rows = new List<TourPoiDisplayItem>();
        double totalMeters = 0;
        Location? previous = null;
        var complete = true;
        foreach (var stop in stops)
        {
            TryGetPosition(stop.PoiId, out var position);
            var meters = previous is not null && position is not null
                ? Location.CalculateDistance(previous, position, DistanceUnits.Kilometers) * 1000
                : (double?)null;
            complete &= position is not null;
            totalMeters += meters ?? 0;
            previous = position;
            rows.Add(new TourPoiDisplayItem
            {
                PoiId = stop.PoiId,
                Order = stop.Order,
                DisplayName = stop.Name,
                SegmentDistance = meters is double distance ? $"+{distance:0} m" : "",
                DetailsLabel = LanguageManager.Get("Chi tiết", "Details", "详情", "상세 보기", "詳細", "Détails")
            });
        }

        poiCollectionView.ItemsSource = rows;
        summaryLabel.IsVisible = complete && stops.Count > 1;
        summaryLabel.Text = LanguageManager.Get(
            $"~{totalMeters:0} m đường thẳng", $"~{totalMeters:0} m straight line",
            $"直线约 {totalMeters:0} 米", $"직선 약 {totalMeters:0}m",
            $"直線で約 {totalMeters:0}m", $"~{totalMeters:0} m à vol d’oiseau");
    }

    private bool TryGetPosition(int poiId, out Location? location)
    {
        if (places.TryGetValue(poiId, out var poi) && PlaceMapPoint.HasCoordinates(poi.Latitude, poi.Longitude))
        {
            location = new Location(poi.Latitude, poi.Longitude);
            return true;
        }
        location = null;
        return false;
    }

    private async void OnPoiSelected(object sender, SelectionChangedEventArgs e)
    {
        if (selectedStop is not null)
            selectedStop.IsSelected = false;
        selectedStop = e.CurrentSelection.FirstOrDefault() as TourPoiDisplayItem;
        if (selectedStop is null)
            return;

        selectedStop.IsSelected = true;
        if (tourMapCard.IsVisible)
            await RunMapScriptAsync($"window.focusStop?.({selectedStop.Order});");
    }

    private async void OnOpenStopClicked(object sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: TourPoiDisplayItem stop, IsEnabled: true } button)
            return;
        button.IsEnabled = false;
        try
        {
            var poi = places.GetValueOrDefault(stop.PoiId) ?? await PoiNavigationService.LoadPoiAsync(stop.PoiId);
            if (poi is null)
                throw new InvalidOperationException("Place unavailable.");

            var location = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>() == PermissionStatus.Granted
                ? await Geolocation.Default.GetLastKnownLocationAsync()
                : null;
            double? distance = location is not null && PlaceMapPoint.HasCoordinates(poi.Latitude, poi.Longitude)
                ? Location.CalculateDistance(location, new Location(poi.Latitude, poi.Longitude), DistanceUnits.Kilometers) * 1000
                : null;
            Preferences.Set("highlight_poi_id", poi.Id);
            await Navigation.PushAsync(new PoiInfoPage(poi, distance));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TOUR STOP] {ex.Message}");
            await DisplayAlert(routeErrorTitle.Text, LanguageManager.Get("Không mở được quán này. Hãy thử lại.",
                "Could not open this place. Please try again.", "无法打开此餐馆，请重试。",
                "이 식당을 열 수 없습니다. 다시 시도하세요.", "飲食店を開けません。再試行してください。",
                "Impossible d’ouvrir ce restaurant. Réessayez."), "OK");
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    private async Task RunMapScriptAsync(string script)
    {
        try
        {
            await tourMap.EvaluateJavaScriptAsync(script);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TOUR MAP] {ex.Message}");
        }
    }

    private async void OnResetMapClicked(object sender, EventArgs e) =>
        await RunMapScriptAsync("window.resetMap?.();");

    private async void OnRetryRouteClicked(object sender, EventArgs e) => await LoadRouteAsync();

    private async void OnBackClicked(object sender, EventArgs e) => await Navigation.PopAsync();
}
