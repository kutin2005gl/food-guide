using FoodGuideApp.Models;
using FoodGuideApp.Services;
using Microsoft.Maui.Networking;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace FoodGuideApp;

public partial class TourDetailPage : ContentPage
{
    private const string RouteMapAssetName = "tour-map.html";
    private static readonly TimeSpan MapLoadTimeout = TimeSpan.FromSeconds(10);

    private readonly Tour tour;
    private readonly TourApiService tourApi = new();
    private readonly PoiService poiService = new();
    private readonly TourRouteService routeService = new();
    private Dictionary<int, Poi> places = [];
    private TourPoiDisplayItem? selectedStop;
    private Tour displayTour;
    private string displayLanguage;

    private (string Id, TaskCompletionSource<bool> Readiness)? mapLoad;
    private bool isMapReady;
    private bool isRouteLoading;
    private bool isRouteLoaded;
    private string? routePayload;

    public TourDetailPage(Tour tour)
    {
        InitializeComponent();
        tourMap.Navigating += MapNavigation.OpenExternalLink;
        this.tour = tour;
        displayTour = tour;
        displayLanguage = tour.ContentLanguage;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        ApplyLocalization();
        UpdateTourSessionControls();
        await Task.WhenAll(LoadMapAndRouteAsync(), RefreshTranslationAsync());
    }

    private MainPage? GetMainPage() => Handler?.MauiContext?.Services.GetService<MainPage>();

    private void UpdateTourSessionControls()
    {
        var mainPage = GetMainPage();
        var isActive = mainPage?.ActiveTourId == tour.Id;
        tourSessionButton.Text = isActive ? LocalizationHelper.EndTour : LocalizationHelper.StartTour;
        tourSessionStatus.IsVisible = isActive && mainPage?.IsTourTracking == false;
        tourSessionStatus.Text = LocationProvider.IsEnabled
            ? LocalizationHelper.LocationUnavailable
            : LocalizationHelper.LocationDisabled;
    }

    private async void OnTourSessionClicked(object? sender, EventArgs e)
    {
        if (GetMainPage() is not { } mainPage)
            return;

        tourSessionButton.IsEnabled = false;
        try
        {
            await mainPage.SetActiveTourAsync(mainPage.ActiveTourId == tour.Id ? null : tour.Id);
            UpdateTourSessionControls();
        }
        finally
        {
            tourSessionButton.IsEnabled = true;
        }
    }

    private void ApplyLocalization()
    {
        UpdateTourText();

        var count = tour.Pois?.Count ?? 0;
        stopCountStamp.IsVisible = count > 0;
        emptyStopsLabel.IsVisible = count == 0;
        stopCountLabel.Text = LanguageManager.Get(
            $"{count} ĐIỂM DỪNG", count == 1 ? "1 STOP" : $"{count} STOPS", $"{count} 个停靠点",
            $"{count}개 정류장", $"{count} か所", count == 1 ? "1 ÉTAPE" : $"{count} ÉTAPES");
        estimateLabel.Text = LanguageManager.Get("LỘ TRÌNH ƯỚC LƯỢNG", "ESTIMATED ROUTE", "估算路线",
            "예상 경로", "推定ルート", "ITINÉRAIRE ESTIMÉ");
        poiSectionTitleLabel.Text = LanguageManager.Get("Danh sách điểm dừng", "Stops", "停靠点",
            "정류장 목록", "立ち寄り先", "Étapes");
        routeErrorTitle.Text = LanguageManager.Get("Không tải được lộ trình", "Route unavailable",
            "无法加载路线", "경로를 불러올 수 없습니다", "ルートを読み込めません", "Itinéraire indisponible");
        retryRouteButton.Text = LanguageManager.Get("Thử lại", "Retry", "重试", "다시 시도", "再試行", "Réessayer");
        retryMapButton.Text = retryRouteButton.Text;
        emptyStopsLabel.Text = LanguageManager.Get("Tour chưa có điểm dừng.", "This tour has no stops.", "此路线暂无停靠点。",
            "이 투어에는 정류장이 없습니다.", "このツアーに立ち寄り先はありません。", "Ce circuit ne comporte aucune étape.");
        SemanticProperties.SetDescription(tourMap, LanguageManager.Get(
            "Bản đồ lộ trình đi bộ của tour", "Walking route map of the tour", "路线步行地图",
            "투어 도보 경로 지도", "ツアーの徒歩ルート地図", "Carte de l'itinéraire à pied"));

        if (poiCollectionView.ItemsSource is null)
            ShowStops([], null);
    }

    private void UpdateTourText()
    {
        tourNameLabel.Text = Title = displayTour.DisplayName;
        tourDescriptionLabel.Text = displayTour.DisplayDescription;
        tourDescriptionLabel.IsVisible = !string.IsNullOrWhiteSpace(tourDescriptionLabel.Text);
    }

    private async Task RefreshTranslationAsync()
    {
        var language = LanguageManager.CurrentLanguage;
        if (displayLanguage == language)
            return;

        displayLanguage = language;
        var cached = await tourApi.GetCachedToursAsync(language);
        ApplyTourText(cached, language);
        var refreshed = await tourApi.RefreshToursAsync(language);
        ApplyTourText(refreshed, language);
    }

    private void ApplyTourText(List<Tour>? tours, string language)
    {
        if (language == LanguageManager.CurrentLanguage && tours?.Find(item => item.Id == tour.Id) is { } localizedTour)
        {
            displayTour = localizedTour;
            UpdateTourText();
        }
    }

    private Task LoadMapAndRouteAsync() =>
        Task.WhenAll(LoadRouteMapSourceAsync(), isRouteLoaded ? Task.CompletedTask : LoadRouteAsync());

    private async Task LoadRouteMapSourceAsync()
    {
        if (isMapReady)
            return;

        mapLoad?.Readiness.TrySetResult(false);
        var loadId = Guid.NewGuid().ToString("N");
        var readiness = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        mapLoad = (loadId, readiness);
        retryMapButton.IsVisible = false;
        mapStatusLabel.Text = LanguageManager.Get("Đang tải lộ trình…", "Loading route…", "正在加载路线…",
            "경로를 불러오는 중…", "ルートを読み込み中…", "Chargement de l’itinéraire…");
        var ready = false;
        try
        {
            await using var stream = await FileSystem.OpenAppPackageFileAsync(RouteMapAssetName);
            using var reader = new StreamReader(stream);
            var html = await reader.ReadToEndAsync();
            if (mapLoad?.Id != loadId)
                return;

            tourMap.Source = new HtmlWebViewSource { Html = html.Replace("__MAP_LOAD_ID__", loadId) };
            ready = await readiness.Task.WaitAsync(MapLoadTimeout);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TOUR MAP] Không nạp được {RouteMapAssetName}: {ex.Message}");
        }

        if (mapLoad?.Id != loadId)
            return;

        mapLoad = null;
        isMapReady = ready;
        if (isMapReady)
        {
            mapStatusOverlay.IsVisible = false;
            resetMapButton.IsVisible = true;
            await RenderRouteAsync();
            return;
        }

        mapStatusLabel.Text = LanguageManager.Get("Không tải được bản đồ", "Could not load the map",
            "无法加载地图", "지도를 불러올 수 없습니다", "地図を読み込めません", "Impossible de charger la carte");
        retryMapButton.IsVisible = true;
    }

    private async void OnTourMapNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (e.Result != WebNavigationResult.Success || mapLoad is not { } load)
            return;

        try
        {
            var status = await tourMap.EvaluateJavaScriptAsync(
                "typeof getTourMapReadiness === 'function' ? getTourMapReadiness() : ''");
            // Match the HTML load ID so a late navigation cannot complete a retry.
            status = status?.Trim('"');
            if (status == $"{load.Id}:ready")
                load.Readiness.TrySetResult(true);
            else if (status == $"{load.Id}:failed")
                load.Readiness.TrySetResult(false);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TOUR MAP JS ERROR] {ex.Message}");
        }
    }

    // Lấy toạ độ các điểm, xin đường đi bộ từ OSRM (hoặc ước lượng) rồi vẽ lên bản đồ.
    private async Task LoadRouteAsync()
    {
        if (isRouteLoading)
            return;

        isRouteLoading = true;
        retryRouteButton.IsEnabled = false;
        try
        {
            var pois = await poiService.GetPoisAsync();
            places = pois.DistinctBy(poi => poi.Id).ToDictionary(poi => poi.Id);

            var ordered = (tour.Pois ?? []).OrderBy(stop => stop.Order).ToList();
            var stops = ordered
                .Where(stop => places.TryGetValue(stop.PoiId, out var poi) && HasUsableCoordinate(poi))
                .Select(stop => new TourStop(stop.Order, stop.PoiId, stop.Name,
                    places[stop.PoiId].Latitude, places[stop.PoiId].Longitude))
                .ToList();
            TourRoute? route = null;
            if (stops.Count >= 2)
            {
                route = Connectivity.Current.NetworkAccess == NetworkAccess.Internet
                    ? await routeService.GetWalkingRouteAsync(stops)
                    : TourRouteService.BuildEstimatedRoute(stops);
            }
            var missingStops = stops.Count < ordered.Count;

            ShowStops(stops, route);
            summaryLabel.IsVisible = route is { DistanceMeters: > 0 };
            summaryLabel.Text = route is null ? "" : FormatRouteSummary(route.DistanceMeters, route.DurationSeconds);
            estimateStamp.IsVisible = route is { IsEstimated: true };
            routeErrorCard.IsVisible = missingStops || route is { IsEstimated: true };
            routeErrorLabel.Text = missingStops
                ? LanguageManager.Get(
                    "Không tải được đủ vị trí của các điểm dừng. Kiểm tra kết nối rồi thử lại.",
                    "Some stop locations could not be loaded. Check your connection and try again.",
                    "部分停靠点的位置无法加载。请检查连接后重试。",
                    "일부 정류장 위치를 불러오지 못했습니다. 연결을 확인한 후 다시 시도하세요.",
                    "一部の立ち寄り先を読み込めませんでした。接続を確認して再試行してください。",
                    "Certaines étapes n’ont pas pu être chargées. Vérifiez votre connexion et réessayez.")
                : LanguageManager.Get(
                    "Đường đi trên bản đồ đang được nối thẳng giữa các quán nên chỉ là ước lượng.",
                    "The map joins the places with straight lines, so the route is only an estimate.",
                    "地图用直线连接各店铺，路线仅为估算。",
                    "지도에서 가게를 직선으로 연결했으므로 경로는 추정치입니다.",
                    "地図上は店舗を直線で結んでいるため、ルートは推定です。",
                    "La carte relie les adresses en ligne droite : l’itinéraire n’est qu’une estimation.");
            isRouteLoaded = !routeErrorCard.IsVisible && !poiService.LastLoadFailed;

            routePayload = BuildRoutePayload(stops, route);
            await RenderRouteAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TOUR MAP] Lỗi tải lộ trình: {ex}");
            routeErrorCard.IsVisible = true;
        }
        finally
        {
            isRouteLoading = false;
            retryRouteButton.IsEnabled = true;
        }
    }

    // Quãng đường mỗi chặng lấy từ chính lộ trình (OSRM hoặc ước lượng).
    private void ShowStops(IReadOnlyList<TourStop> positioned, TourRoute? route)
    {
        var segments = new Dictionary<int, string>();
        if (route is not null && route.LegMeters.Count == positioned.Count - 1)
        {
            segments[positioned[0].Order] = LanguageManager.Get("xuất phát", "start", "起点", "출발", "出発", "départ");
            for (var i = 1; i < positioned.Count; i++)
                segments[positioned[i].Order] = $"+{route.LegMeters[i - 1]:0} m";
        }

        selectedStop = null;
        poiCollectionView.ItemsSource = (tour.Pois ?? []).OrderBy(stop => stop.Order)
            .Select(stop => new TourPoiDisplayItem
            {
                PoiId = stop.PoiId,
                Order = stop.Order,
                DisplayName = stop.Name,
                SegmentDistance = segments.GetValueOrDefault(stop.Order, ""),
                DetailsLabel = LanguageManager.Get("Chi tiết", "Details", "详情", "상세 보기", "詳細", "Détails")
            })
            .ToList();
    }

    private async Task RenderRouteAsync()
    {
        if (!isMapReady || routePayload is null)
            return;

        // Truyền dạng base64: EvaluateJavaScriptAsync của MAUI làm hỏng dấu \ trong chuỗi JSON.
        var base64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(routePayload));
        await RunMapScriptAsync($"renderTourBase64(\"{base64}\");");
    }

    private static string BuildRoutePayload(IReadOnlyList<TourStop> stops, TourRoute? route) =>
        JsonSerializer.Serialize(new
        {
            stops = stops.Select(s => new { order = s.Order, name = s.Name, lat = s.Latitude, lng = s.Longitude }),
            route = route == null ? null : new { path = route.Path, estimated = route.IsEstimated },
            emptyText = LanguageManager.Get(
                "Chưa có toạ độ cho các điểm trong tour.",
                "No coordinates available for this tour's places.",
                "此路线的地点暂无坐标。",
                "이 투어 장소의 좌표가 없습니다.",
                "このツアーのスポットに座標がありません。",
                "Aucune coordonnée disponible pour les lieux de ce circuit."),
            labels = new
            {
                stop = LanguageManager.Get("Điểm", "Stop", "站点", "지점", "スポット", "Étape"),
                start = LanguageManager.Get("Xuất phát", "Start", "起点", "출발", "出発", "Départ"),
                end = LanguageManager.Get("Điểm cuối", "Finish", "终点", "도착", "ゴール", "Arrivée")
            }
        });

    // "1,4 km · ~18 phút đi bộ" theo ngôn ngữ đang chọn.
    private static string FormatRouteSummary(double meters, double seconds)
    {
        var culture = LanguageManager.CurrentLanguage switch
        {
            "en" => CultureInfo.GetCultureInfo("en-US"),
            "zh" => CultureInfo.GetCultureInfo("zh-CN"),
            "ko" => CultureInfo.GetCultureInfo("ko-KR"),
            "ja" => CultureInfo.GetCultureInfo("ja-JP"),
            "fr" => CultureInfo.GetCultureInfo("fr-FR"),
            _ => CultureInfo.GetCultureInfo("vi-VN")
        };

        string distance = meters < 1000
            ? $"{Math.Round(meters / 10) * 10:0} m"
            : string.Format(culture, "{0:0.0} km", meters / 1000);

        int totalMinutes = Math.Max(1, (int)Math.Round(seconds / 60));
        int hours = totalMinutes / 60;
        int minutes = totalMinutes % 60;

        string duration = hours == 0
            ? LanguageManager.Get($"{minutes} phút", $"{minutes} min", $"{minutes} 分钟", $"{minutes}분", $"{minutes}分", $"{minutes} min")
            : LanguageManager.Get(
                $"{hours} giờ {minutes} phút",
                $"{hours} h {minutes} min",
                $"{hours} 小时 {minutes} 分钟",
                $"{hours}시간 {minutes}분",
                $"{hours}時間{minutes}分",
                $"{hours} h {minutes} min");

        return LanguageManager.Get(
            $"{distance} · ~{duration} đi bộ",
            $"{distance} · ~{duration} walk",
            $"{distance} · 步行约 {duration}",
            $"{distance} · 도보 약 {duration}",
            $"{distance} · 徒歩約{duration}",
            $"{distance} · ~{duration} à pied");
    }

    // Chạm một điểm trong danh sách → bản đồ zoom tới marker đó.
    private async void OnPoiSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (selectedStop is not null)
            selectedStop.IsSelected = false;
        selectedStop = e.CurrentSelection.FirstOrDefault() as TourPoiDisplayItem;
        if (selectedStop is null)
            return;

        selectedStop.IsSelected = true;
        if (isMapReady)
            await RunMapScriptAsync($"focusStop({selectedStop.Order});");
    }

    private async void OnOpenStopClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: TourPoiDisplayItem stop, IsEnabled: true } button)
            return;
        button.IsEnabled = false;
        try
        {
            var poi = places.GetValueOrDefault(stop.PoiId) ?? await PoiNavigationService.LoadPoiAsync(stop.PoiId);
            if (poi is null)
                throw new InvalidOperationException("Place unavailable.");

            var location = await LocationProvider.GetApproximateLocationAsync();
            double? distance = location is not null && HasUsableCoordinate(poi)
                ? location.DistanceToMeters(poi.Latitude, poi.Longitude)
                : null;
            Preferences.Set("highlight_poi_id", poi.Id);
            await Navigation.PushAsync(new PoiInfoPage(poi, distance));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TOUR STOP] {ex.Message}");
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
            Debug.WriteLine($"[TOUR MAP JS ERROR] {ex.Message}");
        }
    }

    private async void OnResetMapClicked(object? sender, EventArgs e)
    {
        if (isMapReady)
            await RunMapScriptAsync("resetMap();");
    }

    private async void OnRetryRouteClicked(object? sender, EventArgs e)
    {
        if (isMapReady)
            await RunMapScriptAsync("retryTiles();");

        await LoadMapAndRouteAsync();
    }

    private async void OnBackClicked(object? sender, EventArgs e) => await Navigation.PopAsync();

    // Toạ độ (0,0) nghĩa là POI chưa được nhập vị trí, bỏ qua khi vẽ lộ trình.
    private static bool HasUsableCoordinate(Poi poi) =>
        PlaceMapPoint.HasCoordinates(poi.Latitude, poi.Longitude) && !(poi.Latitude == 0 && poi.Longitude == 0);
}
