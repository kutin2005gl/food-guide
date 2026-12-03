using FoodGuideApp.Models;
using FoodGuideApp.Services;
using Microsoft.Maui.Storage;
using Microsoft.Maui.Devices.Sensors;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace FoodGuideApp;

/// <summary>Một dòng trong danh sách điểm của trang chi tiết tour.</summary>
public class TourStopListItem
{
    public int Order { get; init; }
    public int PoiId { get; init; }
    public string DisplayName { get; init; } = "";
    public string DetailButtonText { get; init; } = "";
}

public partial class TourDetailPage : ContentPage
{
    private const string RouteMapAssetName = "tour-map.html";

    private readonly Tour currentTour;
    private readonly PoiService poiService = new();
    private readonly TourRouteService routeService = new();

    private List<TourStopListItem> poiDisplayItems = new();
    private Dictionary<int, Poi> poisById = new();

    private bool isMapSourceLoaded;
    private bool isMapReady;
    private bool isRouteLoading;
    private bool isRouteRendered;
    private string? pendingRoutePayload;

    public TourDetailPage(Tour tour)
    {
        InitializeComponent();
        currentTour = tour;
        ApplyLocalization();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        ApplyLocalization();
        LoadPoiDisplayItems();
        await LoadRouteMapSourceAsync();
        await LoadRouteAsync();
    }

    private void ApplyLocalization()
    {
        Title = currentTour.DisplayName;
        tourNameLabel.Text = currentTour.DisplayName;
        tourDescriptionLabel.Text = currentTour.DisplayDescription;

        poiSectionTitleLabel.Text = LanguageManager.Get(
            "Danh sách điểm tham quan / ẩm thực",
            "List of sightseeing / food places",
            "景点 / 美食地点列表",
            "관광지 / 음식 장소 목록",
            "観光地 / グルメスポット一覧",
            "Liste des lieux touristiques / gastronomiques"
        );

        SemanticProperties.SetDescription(routeMapWebView, LanguageManager.Get(
            "Bản đồ lộ trình đi bộ của tour",
            "Walking route map of the tour",
            "路线步行地图",
            "투어 도보 경로 지도",
            "ツアーの徒歩ルート地図",
            "Carte de l'itinéraire à pied"));
    }

    private void LoadPoiDisplayItems()
    {
        string detailText = LanguageManager.Get("Chi tiết", "Details", "详情", "상세", "詳細", "Détails");

        poiDisplayItems = currentTour.Pois
            .OrderBy(p => p.Order)
            .Select(tp => new TourStopListItem
            {
                Order = tp.Order,
                PoiId = tp.PoiId,
                DisplayName = tp.Name,
                DetailButtonText = detailText
            })
            .ToList();

        poiCollectionView.ItemsSource = null;
        poiCollectionView.ItemsSource = poiDisplayItems;
    }

    // Công dụng: nạp trang HTML Leaflet (Resources/Raw/tour-map.html) vào WebView một lần.
    private async Task LoadRouteMapSourceAsync()
    {
        if (isMapSourceLoaded)
            return;

        isMapSourceLoaded = true;
        try
        {
            await using var stream = await FileSystem.OpenAppPackageFileAsync(RouteMapAssetName);
            using var reader = new StreamReader(stream);
            routeMapWebView.Source = new HtmlWebViewSource { Html = await reader.ReadToEndAsync() };
        }
        catch (Exception ex)
        {
            isMapSourceLoaded = false;
            Debug.WriteLine($"[TOUR MAP] Không nạp được {RouteMapAssetName}: {ex.Message}");
        }
    }

    private async void OnRouteMapNavigated(object sender, WebNavigatedEventArgs e)
    {
        if (e.Result != WebNavigationResult.Success)
            return;

        isMapReady = true;

        if (pendingRoutePayload != null)
        {
            await RenderRouteAsync(pendingRoutePayload);
        }
        else
        {
            await EvaluateMapScriptAsync($"setStatus({JsonSerializer.Serialize(LanguageManager.Get(
                "Đang tải lộ trình…",
                "Loading route…",
                "正在加载路线…",
                "경로를 불러오는 중…",
                "ルートを読み込み中…",
                "Chargement de l'itinéraire…"))});");
        }
    }

    // Công dụng: lấy toạ độ các điểm, xin đường đi bộ từ OSRM (hoặc ước lượng) rồi vẽ lên bản đồ.
    private async Task LoadRouteAsync()
    {
        if (isRouteLoading || isRouteRendered)
            return;

        isRouteLoading = true;
        try
        {
            var pois = await poiService.GetPoisAsync();
            poisById = pois.GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First());

            var stops = currentTour.Pois
                .OrderBy(p => p.Order)
                .Select(tp => poisById.TryGetValue(tp.PoiId, out var poi) && HasUsableCoordinate(poi.Latitude, poi.Longitude)
                    ? new TourStop(tp.Order, tp.PoiId, tp.Name, poi.Latitude, poi.Longitude)
                    : null)
                .OfType<TourStop>()
                .ToList();

            TourRoute? route = stops.Count >= 2 ? await routeService.GetWalkingRouteAsync(stops) : null;

            pendingRoutePayload = BuildRoutePayload(stops, route);
            if (isMapReady)
                await RenderRouteAsync(pendingRoutePayload);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TOUR MAP] Lỗi tải lộ trình: {ex}");
            pendingRoutePayload = BuildRoutePayload(new List<TourStop>(), null);
            if (isMapReady)
                await RenderRouteAsync(pendingRoutePayload);
        }
        finally
        {
            isRouteLoading = false;
        }
    }

    private async Task RenderRouteAsync(string payload)
    {
        await EvaluateMapScriptAsync($"renderTour({JsonSerializer.Serialize(payload)});");
        isRouteRendered = true;
    }

    private static string BuildRoutePayload(IReadOnlyList<TourStop> stops, TourRoute? route)
    {
        string? summary = null;
        string? note = null;

        if (route != null && route.DistanceMeters > 0)
        {
            summary = FormatRouteSummary(route.DistanceMeters, route.DurationSeconds);
            if (route.IsEstimated)
            {
                note = LanguageManager.Get(
                    "Lộ trình ước lượng",
                    "Estimated route",
                    "估算路线",
                    "예상 경로",
                    "推定ルート",
                    "Itinéraire estimé");
            }
        }

        var payload = new
        {
            stops = stops.Select(s => new { order = s.Order, name = s.Name, lat = s.Latitude, lng = s.Longitude }),
            route = route == null ? null : new { path = route.Path, estimated = route.IsEstimated },
            summary,
            note,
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
        };

        return JsonSerializer.Serialize(payload);
    }

    // Công dụng: "1,4 km · ~18 phút đi bộ" theo ngôn ngữ đang chọn.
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

    private async Task EvaluateMapScriptAsync(string script)
    {
        if (!isMapReady)
            return;

        try
        {
            await routeMapWebView.EvaluateJavaScriptAsync(script);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TOUR MAP JS ERROR] {ex.Message}");
        }
    }

    // Chạm một điểm trong danh sách → bản đồ zoom tới marker đó.
    private async void OnPoiSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not TourStopListItem selected)
            return;

        ((CollectionView)sender).SelectedItem = null;

        if (isRouteRendered)
            await EvaluateMapScriptAsync($"focusStop({selected.Order});");
    }

    // Nút "Chi tiết" → mở trang thông tin POI như trước.
    private async void OnPoiDetailClicked(object sender, EventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is not TourStopListItem selectedPoi)
            return;

        try
        {
            if (!poisById.TryGetValue(selectedPoi.PoiId, out var fullPoi))
            {
                var pois = await poiService.GetPoisAsync();
                fullPoi = pois.FirstOrDefault(p => p.Id == selectedPoi.PoiId);
            }

            if (fullPoi == null)
            {
                await DisplayAlert(
                    LanguageManager.Get("Lỗi", "Error", "错误", "오류", "エラー", "Erreur"),
                    LanguageManager.Get(
                        "Không tìm thấy thông tin POI.",
                        "POI information not found.",
                        "未找到 POI 信息。",
                        "POI 정보를 찾을 수 없습니다.",
                        "POI 情報が見つかりません。",
                        "Informations du POI introuvables."
                    ),
                    "OK");
                return;
            }

            if (!IsValidCoordinate(fullPoi.Latitude, fullPoi.Longitude))
            {
                await DisplayAlert(
                    LanguageManager.Get("Lỗi", "Error", "错误", "오류", "エラー", "Erreur"),
                    $"{LanguageManager.Get("Tọa độ POI không hợp lệ", "Invalid POI coordinates", "POI 坐标无效", "잘못된 POI 좌표", "無効な POI 座標", "Coordonnées POI invalides")}\n{fullPoi.Name}\nLat: {fullPoi.Latitude}\nLng: {fullPoi.Longitude}",
                    "OK");
                return;
            }

            double distanceMeters = 0;

            var location = await Geolocation.Default.GetLocationAsync(
                new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(5)));

            if (location != null)
            {
                distanceMeters = Location.CalculateDistance(
                    location,
                    new Location(fullPoi.Latitude, fullPoi.Longitude),
                    DistanceUnits.Kilometers) * 1000;
            }

            Preferences.Set("poi_name", fullPoi.Name);
            Preferences.Set("poi_description", GetPoiDescriptionByLanguage(fullPoi));
            Preferences.Set("poi_image_url", fullPoi.ImageUrl ?? "");
            Preferences.Set("poi_distance", distanceMeters.ToString("F1"));
            Preferences.Set("highlight_poi_id", fullPoi.Id);

            await Navigation.PushAsync(new PoiInfoPage());
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                LanguageManager.Get("Lỗi", "Error", "错误", "오류", "エラー", "Erreur"),
                ex.Message,
                "OK");
        }
    }

    private string GetPoiDescriptionByLanguage(Poi poi)
    {
        string lang = LanguageManager.CurrentLanguage.ToLower();

        var translation = poi.Translations?
            .FirstOrDefault(t => !string.IsNullOrWhiteSpace(t.Language) &&
                                 t.Language.Trim().ToLower() == lang);

        return translation?.Text ?? poi.Description;
    }

    private bool IsValidCoordinate(double lat, double lng)
    {
        return lat >= -90 && lat <= 90 &&
               lng >= -180 && lng <= 180;
    }

    // Toạ độ (0,0) nghĩa là POI chưa được nhập vị trí, bỏ qua khi vẽ lộ trình.
    private bool HasUsableCoordinate(double lat, double lng)
        => IsValidCoordinate(lat, lng) && !(lat == 0 && lng == 0);
}
