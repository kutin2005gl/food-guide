using System.Globalization;
using FoodGuideApp.Models;
using FoodGuideApp.Services;
using Microsoft.Maui.Devices.Sensors;

namespace FoodGuideApp;

public partial class PoiListPage : ContentPage
{
    private readonly PoiService poiService = new();
    private List<PoiListItemViewModel> items = [];
    private Location? location;
    private bool sortByName;
    private bool loading;
    private bool locating;
    private bool openingPlace;

    public PoiListPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        pageTitleLabel.Text = Title = LanguageManager.Get("Quán ăn", "Places", "餐馆", "식당", "飲食店", "Restaurants");
        poiListSubtitleLabel.Text = UiText.PoiListSubtitle;
        searchEntry.Placeholder = LanguageManager.Get("Tìm quán ăn, món ngon…", "Find places or dishes…",
            "搜索餐馆或菜肴…", "식당 또는 음식 검색…", "飲食店や料理を検索…", "Rechercher un restaurant ou un plat…");
        sortLabel.Text = LanguageManager.Get("Sắp xếp theo", "Sort by", "排序", "정렬", "並べ替え", "Trier par");
        nearSortButton.Text = LanguageManager.Get("Gần nhất", "Nearest", "最近", "가까운 순", "近い順", "Proximité");
        nameSortButton.Text = LanguageManager.Get("Tên A–Z", "Name A–Z", "名称 A–Z", "이름순", "名前順", "Nom A–Z");
        retryButton.Text = LanguageManager.Get("Thử lại", "Retry", "重试", "다시 시도", "再試行", "Réessayer");
        await Task.WhenAll(LoadPoisAsync(), UpdateLocationAsync());
    }

    private async Task LoadPoisAsync()
    {
        if (loading)
            return;
        loading = true;
        loadingIndicator.IsRunning = loadingIndicator.IsVisible = items.Count == 0;
        if (loadingIndicator.IsVisible)
            emptyCard.IsVisible = false;

        try
        {
            var cached = await PoiCacheService.LoadAsync();
            if (cached.Count > 0)
                ShowPois(cached);

            var pois = await poiService.GetPoisAsync();
            if (!poiService.LastLoadFailed || items.Count == 0)
                ShowPois(pois);
        }
        finally
        {
            loading = loadingIndicator.IsRunning = loadingIndicator.IsVisible = false;
        }
    }

    private void ShowPois(IReadOnlyList<Poi> pois)
    {
        var language = LanguageManager.CurrentLanguage;
        items = pois.Select(poi => new PoiListItemViewModel(
            poi,
            PoiNavigationService.GetPoiTextByLanguage(poi, language),
            PoiNavigationService.CreateCachedImageSource(poi.ImageUrl),
            GetDistance(poi, location),
            string.Join(" · ", (poi.Translations ?? [])
                .Where(t => !string.IsNullOrWhiteSpace(t.Language) && !string.IsNullOrWhiteSpace(t.Text))
                .Select(t => t.Language.ToUpperInvariant()).Distinct())
        )).ToList();
        loadingIndicator.IsRunning = loadingIndicator.IsVisible = false;
        ShowPlaces();
    }

    private async Task UpdateLocationAsync()
    {
        if (locating)
            return;

        locating = true;
        try
        {
            var updatedLocation = await GetLocationAsync();
            if (location is null && updatedLocation is null)
                return;

            location = updatedLocation;
            if (items.Count == 0)
                return;

            items = items.Select(item => item with { DistanceMeters = GetDistance(item.Poi, location) }).ToList();
            ShowPlaces();
        }
        finally
        {
            locating = false;
        }
    }

    private void ShowPlaces()
    {
        if (poiCollectionView is null || loadingIndicator?.IsVisible == true)
            return;

        var query = searchEntry.Text?.Trim() ?? "";
        var comparison = CultureInfo.CurrentCulture.CompareInfo;
        const CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        var filtered = items.Where(item => query.Length == 0 ||
            comparison.IndexOf(item.DisplayName, query, options) >= 0 ||
            comparison.IndexOf(item.DisplayDescription, query, options) >= 0);
        var sorted = sortByName
            ? filtered.OrderBy(item => item.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            : filtered.OrderBy(item => item.DistanceMeters ?? double.PositiveInfinity)
                .ThenBy(item => item.DisplayName, StringComparer.CurrentCultureIgnoreCase);
        var visible = sorted.ToList();
        var count = visible.Count;

        countBadge.IsVisible = sortBar.IsVisible = items.Count > 0;
        countLabel.Text = LanguageManager.Get(
            $"{count} QUÁN", count == 1 ? "1 PLACE" : $"{count} PLACES", $"{count} 家餐馆",
            $"{count}개 식당", $"{count} 店", count <= 1 ? $"{count} RESTAURANT" : $"{count} RESTAURANTS");
        poiCollectionView.ItemsSource = visible;
        poiCollectionView.IsVisible = visible.Count > 0;
        emptyCard.IsVisible = visible.Count == 0;
        retryButton.IsVisible = items.Count == 0 && poiService.LastLoadFailed;

        noPoiDataLabel.Text = items.Count > 0
            ? LanguageManager.Get("Không tìm thấy quán", "No matching places", "找不到匹配的餐馆",
                "일치하는 식당이 없습니다", "該当する飲食店がありません", "Aucun restaurant trouvé")
            : retryButton.IsVisible
                ? LanguageManager.Get("Không tải được danh sách quán", "Could not load restaurants", "无法加载餐馆列表",
                    "식당 목록을 불러올 수 없습니다", "飲食店一覧を読み込めません", "Impossible de charger la liste des restaurants")
                : LanguageManager.Get("Chưa có quán nào", "No places yet", "暂无餐馆", "아직 식당이 없습니다",
                    "飲食店はまだありません", "Aucun restaurant pour l’instant");
        emptyHintLabel.Text = retryButton.IsVisible
            ? LanguageManager.Get("Kiểm tra kết nối mạng rồi thử lại.",
                "Check your connection and try again.", "请检查网络连接并重试。", "연결을 확인하고 다시 시도하세요.",
                "通信環境を確認して再試行してください。", "Vérifiez votre connexion puis réessayez.")
            : items.Count > 0
                ? LanguageManager.Get("Thử tên quán hoặc món ăn khác.", "Try another place or dish.",
                    "请换一个餐馆或菜名。", "다른 식당이나 음식을 검색하세요.", "別の店名や料理名を試してください。",
                    "Essayez un autre nom de restaurant ou de plat.")
                : "";
        emptyHintLabel.IsVisible = !string.IsNullOrEmpty(emptyHintLabel.Text);
        ApplySortStyle(nearSortButton, !sortByName);
        ApplySortStyle(nameSortButton, sortByName);
    }

    private void ApplySortStyle(Button button, bool selected)
    {
        var ink = (Color)Application.Current!.Resources["Ink"];
        var paper = (Color)Application.Current.Resources["Surface"];
        button.BackgroundColor = selected ? ink : paper;
        button.TextColor = selected ? paper : ink;
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e) => ShowPlaces();

    private void OnSortClicked(object sender, EventArgs e)
    {
        sortByName = sender == nameSortButton;
        ShowPlaces();
    }

    private async void OnRetryClicked(object sender, EventArgs e) =>
        await Task.WhenAll(LoadPoisAsync(), UpdateLocationAsync());

    private async void OnPoiSelected(object sender, SelectionChangedEventArgs e)
    {
        if (openingPlace || e.CurrentSelection.FirstOrDefault() is not PoiListItemViewModel item)
            return;
        openingPlace = true;
        ((CollectionView)sender).SelectedItem = null;
        Preferences.Set("highlight_poi_id", item.Poi.Id);
        try
        {
            await Navigation.PushAsync(new PoiInfoPage(item.Poi, item.DistanceMeters));
        }
        finally
        {
            openingPlace = false;
        }
    }

    private static async Task<Location?> GetLocationAsync()
    {
        try
        {
            if (await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>() != PermissionStatus.Granted)
                return null;
            return await Geolocation.Default.GetLastKnownLocationAsync()
                ?? await Geolocation.Default.GetLocationAsync(
                    new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(3)));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[POI LOCATION] {ex.Message}");
            return null;
        }
    }

    private static double? GetDistance(Poi poi, Location? location) =>
        location is null || !PlaceMapPoint.HasCoordinates(poi.Latitude, poi.Longitude)
            ? null
            : Location.CalculateDistance(location, new Location(poi.Latitude, poi.Longitude), DistanceUnits.Kilometers) * 1000;
}

public sealed record PoiListItemViewModel(Poi Poi, string DisplayDescription, ImageSource? ImageSource,
    double? DistanceMeters, string DisplayLanguage)
{
    public string DisplayName => Poi.Name ?? LanguageManager.Get(
        "Quán chưa có tên", "Unnamed place", "未命名餐馆", "이름 없는 식당", "名前のない飲食店", "Restaurant sans nom");
    public bool HasLanguages => DisplayLanguage.Length > 0;
    public bool HasImage => ImageSource is not null;
    public bool HasNoImage => !HasImage;

    public string DisplayDistance => DistanceMeters switch
    {
        >= 1000 => $"{DistanceMeters / 1000:0.0} km",
        double distance => $"{distance:0} m",
        _ => LanguageManager.Get("Chưa rõ", "Unknown", "未知", "알 수 없음", "不明", "Inconnue")
    };
}
