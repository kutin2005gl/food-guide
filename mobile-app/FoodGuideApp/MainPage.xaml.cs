using FoodGuideApp.Models;
using FoodGuideApp.Services;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Media;
using System.Diagnostics;
using System.Text.Json;
using SensorLocation = Microsoft.Maui.Devices.Sensors.Location;

namespace FoodGuideApp
{
    public partial class MainPage : ContentPage
    {
        private volatile bool isTracking;
        private CancellationTokenSource? trackingCts;
        private Task? trackingTask;
        private readonly SemaphoreSlim locationRefresh = new(1);
        private ApproxLocation? approximateLocation;
        private Window? locationWindow;
        internal int? ActiveTourId { get; private set; }
        internal bool IsTourTracking => isTracking;

        // Danh sách POI chính dùng cho marker + geofence + TTS
        private volatile List<Poi> geoPois = new();

        // Lưu trạng thái runtime của từng POI (đã vào, đã gần, cooldown...)
        private Dictionary<int, PoiRuntimeState> poiStates = new();

        private bool isMapReady = false;
        private bool mapLoadFailed;
        private bool isInitializing;
        private static readonly TimeSpan MapLoadTimeout = TimeSpan.FromSeconds(10);
        private (string Id, TaskCompletionSource<bool> Readiness)? mapLoad;
        private Task? poiLoad;
        private TimeSpan? narrationDuration;
        private int? narratingPoiId;
        private Poi? nearestPoiCurrent = null;

        // Thời điểm check POI gần nhất để tránh spam
        private DateTime lastPoiCheckTime = DateTime.MinValue;
        private DateTime lastAnalyticsLocationTime = DateTime.MinValue;

        // Debounce kiểm tra POI
        private readonly TimeSpan poiDebounce = TimeSpan.FromSeconds(2);

        // Cooldown tránh TTS đọc lặp liên tục
        private readonly TimeSpan poiCooldown = TimeSpan.FromSeconds(5);
        private readonly TimeSpan nearPoiAlertCooldown = TimeSpan.FromSeconds(20);
        private readonly TimeSpan trackingInterval = TimeSpan.FromSeconds(4);
        private readonly TimeSpan trackingRetryInterval = TimeSpan.FromSeconds(8);
        private readonly TimeSpan firstLocationPollInterval = TimeSpan.FromSeconds(1);
        private readonly TimeSpan locationTimeout = TimeSpan.FromSeconds(6);
        private readonly TimeSpan locationRetryDelay = TimeSpan.FromMilliseconds(700);
        private readonly TimeSpan analyticsLocationInterval = TimeSpan.FromSeconds(15);

        // Ngôn ngữ hiện tại đang chọn
        private string currentLanguage = "vi";

        private GeofenceSettings displayedGeofenceSettings;

        // Tránh chồng nhiều lệnh TTS cùng lúc
        //private bool isSpeaking = false;
        private HashSet<int> spokenPois = new();
        private DateTime lastMapUpdateTime = DateTime.MinValue;
        private readonly AudioQueueManager audioManager;
        private readonly IForegroundTrackingService foregroundTrackingService;
        private int? nearestPoiId = null;
        private bool isManualViewingPoi = false;
        private int? stablePoiId = null;
        private int? pendingPoiId = null;
        private DateTime pendingPoiSince = DateTime.MinValue;
        private readonly TimeSpan poiSwitchDelay = TimeSpan.FromSeconds(2);
        private readonly TimeSpan poiReplayCooldown = TimeSpan.FromSeconds(30);
        private readonly AnalyticsService analytics = new();
        private readonly PoiService poiService = new();
        private const string LeafletHtmlContent = """
<!DOCTYPE html>
<html data-load-id="__MAP_LOAD_ID__">
<head>
  <meta name="viewport" content="width=device-width, initial-scale=1.0">
  <link id="leafletStyles" rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css" />
  <style>
    html, body, #map { height: 100%; margin: 0; padding: 0; background: #eee5d0; }
    .leaflet-popup-content-wrapper { border: 2px solid #1c1a16; border-radius: 6px; box-shadow: 3px 3px #1c1a16; }
    .leaflet-top.leaflet-right { top: var(--map-controls-top, 101px); right: 7px; }
    .leaflet-bar { border: 2px solid #1c1a16 !important; border-radius: 6px !important; box-shadow: 3px 3px #1c1a16; }
    .leaflet-bar a { width: 44px !important; height: 44px !important; line-height: 44px !important; color: #1c1a16; }
    .food-marker { display: grid; place-items: center; background: #00704a; color: white; border: 2px solid #1c1a16; border-radius: 50%; box-shadow: 2px 2px #1c1a16; }
    .food-marker-nearest { outline: 2px solid #faf6ee; outline-offset: -5px; }
    .food-marker-active { background: #c8431f; }
    .leaflet-control-scale-line { border-color: #1c1a16; color: #1c1a16; background: #faf6ee; font-weight: 700; }
    .leaflet-control-attribution { font-size: 10px; }
  </style>
</head>
<body>
  <div id="map"></div>
  <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
  <script>
    let map;
    let userMarker = null;
    let poiLayer;
    let geofenceLayer;

    function initMap() {
      if (map) return;
      map = L.map('map', { zoomControl: false }).setView([10.7596, 106.7045], 17);
      map.attributionControl.setPrefix(false);
      L.tileLayer('https://tile.openstreetmap.de/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
      }).addTo(map);
      L.control.zoom({ position: 'topright' }).addTo(map);
      L.control.scale({ position: 'bottomright', imperial: false }).addTo(map);
      poiLayer = L.layerGroup().addTo(map);
      geofenceLayer = L.layerGroup().addTo(map);
    }

    function getMapReadiness() {
      const loadId = document.documentElement.dataset.loadId;
      try {
        if (!document.getElementById('leafletStyles').sheet) return loadId + ':failed';
        initMap();
        return loadId + ':ready';
      } catch (error) {
        console.error(error);
        return loadId + ':failed';
      }
    }

    function setView(lat, lng, zoom) {
      if (!map) return;
      map.setView([lat, lng], zoom ?? 17);
    }

    function centerMap(lat = 10.7596, lng = 106.7045, zoom = 17) {
      if (map) map.setView(userMarker?.getLatLng() ?? [lat, lng], userMarker ? 17 : zoom);
    }

    function clearUserLocation() {
      userMarker?.remove();
      userMarker = null;
    }

    function setUserLocation(lat, lng) {
      if (!map) return;
      const icon = L.circleMarker([lat, lng], {
        radius: 9,
        color: '#ffffff',
        weight: 2,
        fillColor: '#2563eb',
        fillOpacity: 1
      });

      if (userMarker) {
        userMarker.setLatLng([lat, lng]);
      } else {
        userMarker = icon.addTo(map);
      }
    }

    function renderPois(poisJson) {
      if (!map) return;
      poiLayer.clearLayers();
      const pois = JSON.parse(poisJson);

      pois.forEach(p => {
        const foodIcon = '<svg viewBox="0 0 24 24" width="19" height="19" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M4 4v6a3 3 0 0 0 6 0V4M7 4v16M17 4c-2 2-3 5-3 8h5V4m0 8v8"/></svg>';
        const marker = L.marker([p.lat, p.lng], {
          icon: L.divIcon({
            className: p.isSpeaking ? 'food-marker food-marker-active'
              : p.isNearest ? 'food-marker food-marker-nearest' : 'food-marker',
            iconSize: [34, 34], iconAnchor: [17, 17], html: foodIcon
          }),
          title: p.name
        });
        const popup = document.createElement('strong');
        popup.textContent = p.name;
        marker.bindPopup(popup);
        marker.addTo(poiLayer);
      });
    }

    function renderGeofences(poisJson) {
      if (!map) return;
      geofenceLayer.clearLayers();
      const pois = JSON.parse(poisJson);
      pois.forEach(p => {
        const stroke = p.isSpeaking ? '#c8431f' : '#00704a';
        const fill = p.isSpeaking ? '#c8431f' : '#00704a';
        L.circle([p.lat, p.lng], {
          radius: p.radius,
          color: stroke,
          fillColor: fill,
          fillOpacity: p.isSpeaking ? 0.20 : 0.09,
          dashArray: p.isSpeaking ? null : '4 4',
          weight: 2
        }).addTo(geofenceLayer);
      });
    }
  </script>
</body>
</html>
""";
        // Công dụng: khởi tạo trang map, audio queue và dữ liệu ban đầu.
        public MainPage(NarrationPlaybackService narration, IForegroundTrackingService foregroundTrackingService)
        {
            InitializeComponent();
            this.foregroundTrackingService = foregroundTrackingService;
            mapWebView.Navigating += MapNavigation.OpenExternalLink;
            provincePicker.ItemsSource = Provinces.All.Select(province => province.Name).ToList();
            provincePicker.SelectedItem = Provinces.Selected?.Name;
            LocationProvider.SettingChanged += OnLocationSettingChanged;

            // audio
            audioManager = new AudioQueueManager(narration);
            audioManager.IsStillRelevant = poiId =>
                isTracking && (stablePoiId == poiId || nearestPoiId == poiId);
            audioManager.PlaybackStarted += OnPlaybackStarted;
            audioManager.PlaybackProgress += OnPlaybackProgress;
            audioManager.PlaybackEnded += OnPlaybackEnded;

            audioManager.Start();

            LoadAppSettings();
            displayedGeofenceSettings = GeofenceSettings.Load();

        }

        // Công dụng: khởi tạo dữ liệu ban đầu của trang
        private Task InitializeData()
        {
            var mapTask = LoadMapSourceAsync();
            if (poiLoad is null || (poiLoad.IsCompleted && poiService.LastLoadFailed))
                poiLoad = LoadMapPoisAsync();

            return Task.WhenAll(mapTask, poiLoad);
        }

        private async Task LoadMapPoisAsync()
        {
            await LoadPois();
            await ShowPoisOnMap();
        }

        // Công dụng: tải danh sách POI từ API và loại bỏ POI có tọa độ sai
        private async Task LoadPois()
        {
            try
            {
                var data = await Task.Run(async () =>
                {
                    var validPois = NormalizePoisForTracking(await poiService.GetPoisAsync());
                    var states = validPois.DistinctBy(poi => poi.Id)
                        .ToDictionary(poi => poi.Id, _ => new PoiRuntimeState());
                    return (Pois: validPois, States: states);
                });
                poiStates = data.States;
                geoPois = data.Pois;
                var cacheSuffix = poiService.LastResultFromCache ? " (cache)" : "";
                var count = geoPois.Count;

                Debug.WriteLine($"Đã tải {count} POI hợp lệ");
                resultLabel.Text = LanguageManager.Get(
                    $"Đã tải {count} POI{cacheSuffix}",
                    count == 1 ? $"Loaded 1 POI{cacheSuffix}" : $"Loaded {count} POIs{cacheSuffix}",
                    $"已加载 {count} 个 POI{cacheSuffix}",
                    $"{count}개의 POI를 불러왔습니다{cacheSuffix}",
                    $"{count} 件のPOIを読み込みました{cacheSuffix}",
                    count <= 1 ? $"{count} POI chargé{cacheSuffix}" : $"{count} POI chargés{cacheSuffix}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Lỗi load POI: " + ex);
                resultLabel.Text = LanguageManager.Get(
                     $"Lỗi tải POI: {ex.Message}",
                     $"Error loading POIs: {ex.Message}",
                     $"加载 POI 出错：{ex.Message}",
                     $"POI 로딩 오류: {ex.Message}",
                     $"POI 読み込みエラー: {ex.Message}",
                     $"Erreur de chargement des POI : {ex.Message}");
            }
        }

        // Công dụng: lọc POI có tọa độ hợp lệ trước khi dùng cho map/geofence.
        private List<Poi> NormalizePoisForTracking(IEnumerable<Poi> data)
        {
            var validPois = (data ?? Array.Empty<Poi>())
                .Where(p =>
                {
                    bool valid = IsValidCoordinate(p.Latitude, p.Longitude);

                    if (!valid)
                    {
                        Debug.WriteLine($"[POI INVALID] {p.Name} | Lat={p.Latitude} | Lng={p.Longitude}");
                    }

                    return valid;
                })
                .ToList();

            return validPois;
        }

        private async Task RefreshLocationAsync(bool explain = false, bool retry = false)
        {
            await locationRefresh.WaitAsync();
            try
            {
                if (LocationProvider.IsEnabled)
                {
                    var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                    if (retry)
                    {
                        LocationProvider.ResetDeviceLocation();
                        await LocationProvider.RequestPermissionAsync(retry: true);
                    }
                    else if (explain && !LocationProvider.IsGranted(status) &&
                        !Preferences.Get("location_permission_explained", false))
                    {
                        var intro = new LocationPermissionPage();
                        await Navigation.PushModalAsync(intro);
                        Preferences.Set("location_permission_explained", true);
                        if (await intro.Choice)
                            await LocationProvider.RequestPermissionAsync(retry: false);
                    }
                }

                var canTrack = ActiveTourId.HasValue && await LocationProvider.CanUseDeviceLocationAsync();
                var wasTracking = isTracking;
                if (wasTracking && !canTrack)
                    await StopTrackingAsync();

                if (!isTracking && approximateLocation is null && await LocationProvider.CanUseDeviceLocationAsync())
                    locationLabel.Text = LocalizationHelper.GettingLocation;

                var previous = approximateLocation;
                approximateLocation = await LocationProvider.GetApproximateLocationAsync();
                locationFallback.IsVisible = approximateLocation is null or { IsProvince: true };
                retryLocationButton.IsVisible = LocationProvider.IsEnabled;
                if (!isTracking)
                {
                    var position = approximateLocation;
                    locationLabel.Text = position switch
                    {
                        { IsProvince: false } => $"Lat: {position.Latitude:F6} · Lng: {position.Longitude:F6}",
                        { IsProvince: true } => Provinces.Selected?.Name,
                        _ => LocationProvider.IsEnabled ? LocalizationHelper.LocationUnavailable : ""
                    };
                    if (previous != position || (wasTracking && !isTracking))
                        await ApplyLocationToMapAsync();
                }

                if (!isTracking && ActiveTourId.HasValue && await LocationProvider.CanUseDeviceLocationAsync())
                    await StartTourTrackingAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LOCATION] {ex}");
                if (!isTracking)
                {
                    locationLabel.Text = LocalizationHelper.LocationUnavailable;
                    locationFallback.IsVisible = true;
                    retryLocationButton.IsVisible = LocationProvider.IsEnabled;
                }
            }
            finally
            {
                locationRefresh.Release();
            }
        }

        internal Task SetActiveTourAsync(int? tourId)
        {
            ActiveTourId = tourId;
            return RefreshLocationAsync();
        }

        private async Task StartTourTrackingAsync()
        {
#if ANDROID
            if (OperatingSystem.IsAndroidVersionAtLeast(33) &&
                !Preferences.Get("tracking_notifications_requested", false))
            {
                Preferences.Set("tracking_notifications_requested", true);
                await Permissions.RequestAsync<Permissions.PostNotifications>();
            }
#endif
            if (!ActiveTourId.HasValue || !await LocationProvider.CanUseDeviceLocationAsync())
                return;

            try
            {
                foregroundTrackingService.Start();
            }
            catch
            {
                foregroundTrackingService.Stop();
                throw;
            }

            resultLabel.Text = LanguageManager.Get(
                "Đang bắt đầu theo dõi...",
                "Starting tracking...",
                "开始追踪...",
                "추적 시작 중...",
                "追跡開始中...",
                "Démarrage du suivi...");

            locationLabel.Text = LanguageManager.Get(
                "Đang lấy vị trí...",
                "Getting location...",
                "正在获取位置...",
                "위치 가져오는 중...",
                "位置を取得中...",
                "Obtention de la position...");

            geofenceLabel.Text = LanguageManager.Get(
                "Đang kiểm tra geofence...",
                "Checking geofence...",
                "正在检查地理围栏...",
                "지오펜스 확인 중...",
                "ジオフェンス確認中...",
                "Vérification de la zone...");
            geofenceLabel.TextColor = Color.FromArgb("#c8431f");

            // Reset trạng thái tracking
            isTracking = true;
            liveBadge.IsVisible = true;
            
            lastMapUpdateTime = DateTime.MinValue;
            lastPoiCheckTime = DateTime.MinValue;
            lastAnalyticsLocationTime = DateTime.MinValue;

            var session = new CancellationTokenSource();
            trackingCts = session;
            trackingTask = Task.Run(() => StartTracking(session.Token));
        }
        private async Task StopTrackingAsync()
        {
            isTracking = false;
            trackingCts!.Cancel();
            audioManager.StopAll();
            HideSpeakingBanner();
            foregroundTrackingService.Stop();
            await trackingTask!;
            trackingCts.Dispose();
            trackingCts = null;
            trackingTask = null;
            stablePoiId = null;
            pendingPoiId = null;
            pendingPoiSince = DateTime.MinValue;
            nearestPoiId = null;

            foreach (var state in poiStates.Values)
            {
                state.WasInside = false;
                state.WasNear = false;
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                liveBadge.IsVisible = false;
                geofenceLabel.Text = LanguageManager.Get(
                    "Đã dừng theo dõi",
                    "Tracking stopped",
                    "已停止追踪",
                    "추적 중지됨",
                    "追跡停止",
                    "Suivi arrêté");

                resultLabel.Text = LanguageManager.Get(
                    "Đã dừng theo dõi",
                    "Tracking stopped",
                    "已停止追踪",
                    "추적 중지됨",
                    "追跡停止",
                    "Suivi arrêté");
            });
        }

        // Công dụng: chạy vòng lặp theo dõi vị trí và cập nhật UI theo dữ liệu GPS hiện có.
        private async Task StartTracking(CancellationToken cancellationToken)
        {
            int nullLocationCount = 0;
            bool waitingForFirstLocation = true;
            Stopwatch? missingLocationTimer = null;

            while (!cancellationToken.IsCancellationRequested && LocationProvider.IsEnabled)
            {
                var nextDelay = trackingInterval;

                try
                {
                    var isForegroundServiceRunning = foregroundTrackingService.IsRunning;
                    var location = isForegroundServiceRunning
                        ? foregroundTrackingService.LatestLocation
                        : await GetLocation(cancellationToken);
                    cancellationToken.ThrowIfCancellationRequested();

                    if (location != null && DateTimeOffset.UtcNow - location.Timestamp <= TimeSpan.FromMinutes(2))
                    {
                        var geofenceSettings = GeofenceSettings.Load();
                        nullLocationCount = 0;
                        waitingForFirstLocation = false;
                        missingLocationTimer = null;
                        TrackLocationIfNeeded(location);
                        Debug.WriteLine($"[TRACKING] Current: {location.Latitude}, {location.Longitude}");
                        Debug.WriteLine($"[UI CHECK] Lat={location.Latitude:F6}, Lng={location.Longitude:F6}");
                        string nearbyName = geoPois.Count > 0 ? GetNearbyPoiName(location, geofenceSettings) : "";

                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            if (cancellationToken.IsCancellationRequested || !LocationProvider.IsEnabled)
                                return;

                            locationFallback.IsVisible = false;
                            locationLabel.Text =
                             $"Lat: {location.Latitude:F6}\n" +
                             $"Lng: {location.Longitude:F6}" +
                             (string.IsNullOrEmpty(nearbyName)
                                 ? ""
                                 : LanguageManager.Get(
                                     $"\nGần quầy: {nearbyName}",
                                     $"\nNearby stall: {nearbyName}",
                                     $"\n附近摊位：{nearbyName}",
                                     $"\n근처 매장: {nearbyName}",
                                     $"\n近くの売店: {nearbyName}",
                                     $"\nStand proche : {nearbyName}"));

                            resultLabel.Text = LanguageManager.Get(
                                "Đang theo dõi vị trí...",
                                "Tracking location...",
                                "正在追踪位置...",
                                "위치 추적 중...",
                                "位置を追跡中...",
                                "Suivi de la position...");
                        });

                        if (geoPois.Count > 0)
                        {
                            var nearestPoi = geoPois
                                .Where(poi => IsValidCoordinate(poi.Latitude, poi.Longitude))
                                .Select(poi => new
                                {
                                    Poi = poi,
                                    Distance = SensorLocation.CalculateDistance(
                                        location,
                                        new SensorLocation(poi.Latitude, poi.Longitude),
                                        DistanceUnits.Kilometers) * 1000
                                })
                                .OrderBy(x => x.Distance)
                                .FirstOrDefault();

                            if (nearestPoi != null)
                            {
                                nearestPoiId = nearestPoi.Poi.Id;
                                nearestPoiCurrent = nearestPoi.Poi;

                                Debug.WriteLine($"[TRACKING] POI gần nhất: {nearestPoi.Poi.Name} - {nearestPoi.Distance:F1}m / {geofenceSettings.EffectiveRadius(nearestPoi.Poi.RadiusMeters)}m");

                                MainThread.BeginInvokeOnMainThread(() =>
                                {
                                    UpdateNearestPoiSummary(nearestPoi.Poi, nearestPoi.Distance);
                                    _ = HighlightNearestPoi();
                                });
                            }
                        }

                        var now = DateTime.Now;
                        if (geoPois.Count > 0 && now - lastPoiCheckTime >= poiDebounce)
                        {
                            lastPoiCheckTime = now;

                            CheckNearPoi(location, geofenceSettings);
                            await CheckEnterPoi(location, geofenceSettings);
                        }

                        if (DateTime.Now - lastMapUpdateTime >= trackingInterval)
                        {
                            lastMapUpdateTime = DateTime.Now;

                            MainThread.BeginInvokeOnMainThread(() =>
                            {
                                _ = MoveMapToLocation(location.Latitude, location.Longitude);
                                _ = ShowUserLocation(location.Latitude, location.Longitude);
                            });
                        }
                    }
                    else
                    {
                        nullLocationCount++;
                        missingLocationTimer ??= Stopwatch.StartNew();
                        var missingLocationDuration = missingLocationTimer.Elapsed;
                        nextDelay = trackingRetryInterval;
                        if (waitingForFirstLocation && isForegroundServiceRunning && missingLocationDuration < trackingRetryInterval)
                        {
                            var remainingPollTime = trackingRetryInterval - missingLocationDuration;
                            nextDelay = remainingPollTime < firstLocationPollInterval ? remainingPollTime : firstLocationPollInterval;
                        }
                        Debug.WriteLine($"[TRACKING] location null lần {nullLocationCount}");

                        // Keep the warning at the original two full retry intervals.
                        if (nullLocationCount >= 3 && missingLocationDuration >= 2 * trackingRetryInterval)
                        {
                            MainThread.BeginInvokeOnMainThread(() =>
                            {
                                resultLabel.Text = LanguageManager.Get(
                                    "Tín hiệu GPS chưa ổn định...",
                                    "GPS signal is not stable yet...",
                                    "GPS 信号尚不稳定...",
                                    "GPS 신호가 아직 불안정합니다...",
                                    "GPS信号がまだ安定していません...",
                                    "Le signal GPS n'est pas encore stable...");
                            });
                        }
                    }

                    await Task.Delay(nextDelay, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[TRACKING ERROR] {ex}");

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        resultLabel.Text = LanguageManager.Get(
                             $"Lỗi theo dõi vị trí: {ex.Message}",
                             $"Tracking error: {ex.Message}",
                             $"追踪错误：{ex.Message}",
                             $"추적 오류: {ex.Message}",
                             $"追跡エラー: {ex.Message}",
                             $"Erreur de suivi : {ex.Message}");
                    });

                    try
                    {
                        await Task.Delay(trackingRetryInterval, cancellationToken);
                    }
                    catch (TaskCanceledException)
                    {
                        break;
                    }
                }
            }
        }

        // Công dụng: gửi analytics vị trí theo khoảng thời gian giãn cách để tránh ghi quá dày.
        private void TrackLocationIfNeeded(SensorLocation location)
        {
            var now = DateTime.UtcNow;
            if (now - lastAnalyticsLocationTime < analyticsLocationInterval)
            {
                return;
            }

            lastAnalyticsLocationTime = now;
            _ = analytics.TrackLocation(location.Latitude, location.Longitude);
        }

        // Công dụng: lấy vị trí hiện tại hoặc vị trí gần nhất của thiết bị.
        private async Task<SensorLocation?> GetLocation(CancellationToken cancellationToken = default)
        {
            try
            {
                if (!await LocationProvider.CanUseDeviceLocationAsync())
                    return null;

                var request = new GeolocationRequest(
                    GeolocationAccuracy.Best,
                    locationTimeout);

                Location? location = null;

                for (int i = 1; i <= 2; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    location = await Geolocation.Default.GetLocationAsync(request, cancellationToken);

                    if (location != null)
                    {
                        Debug.WriteLine($"[LOCATION] Lần {i}: {location.Latitude}, {location.Longitude}");
                        return new SensorLocation(location.Latitude, location.Longitude);
                    }

                    Debug.WriteLine($"[LOCATION] null lần {i}, thử lại...");
                    await Task.Delay(locationRetryDelay, cancellationToken);
                }

                var lastKnown = await Geolocation.Default.GetLastKnownLocationAsync();
                if (lastKnown != null && DateTimeOffset.UtcNow - lastKnown.Timestamp <= TimeSpan.FromMinutes(2))
                {
                    Debug.WriteLine($"[LOCATION] Dùng last known: {lastKnown.Latitude}, {lastKnown.Longitude}");
                    return new SensorLocation(lastKnown.Latitude, lastKnown.Longitude);
                }

                Debug.WriteLine("[LOCATION] null sau các lần thử");
                return null;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LOCATION ERROR] {ex.Message}");
                return null;
            }
        }

        // Công dụng: kiểm tra khi người dùng đi vào geofence của POI nào.
        // Hàm sẽ chọn POI phù hợp nhất theo ưu tiên và khoảng cách,
        // cập nhật trạng thái geofence trên giao diện,
        // rồi đưa nội dung thuyết minh vào hàng chờ audio nếu chưa phát trước đó.
        private async Task CheckEnterPoi(SensorLocation location, GeofenceSettings geofenceSettings)
        {
            Poi? bestPoi = null;
            double bestDistance = double.MaxValue;
            var now = DateTime.Now;

            // 1. Tìm POI tốt nhất đang nằm trong geofence
            foreach (var poi in geoPois)
            {
                if (!IsValidCoordinate(poi.Latitude, poi.Longitude))
                {
                    Debug.WriteLine($"[ENTER SKIP INVALID] {poi.Name} | Lat={poi.Latitude} | Lng={poi.Longitude}");
                    continue;
                }

                // Lọc nhanh POI quá xa để đỡ tốn tính toán
                if (Math.Abs(location.Latitude - poi.Latitude) > 0.01 ||
                    Math.Abs(location.Longitude - poi.Longitude) > 0.01)
                {
                    continue;
                }

                double distanceMeters = SensorLocation.CalculateDistance(
                    location,
                    new SensorLocation(poi.Latitude, poi.Longitude),
                    DistanceUnits.Kilometers) * 1000;

                double radius = geofenceSettings.EffectiveRadius(poi.RadiusMeters);
                bool isInside = distanceMeters <= radius;

                Debug.WriteLine($"[ENTER] {poi.Name} | dist={distanceMeters:F1}m | radius={radius}m | inside={isInside}");

                if (!isInside)
                    continue;

                // Ưu tiên: Priority cao hơn, nếu bằng thì gần hơn, nếu vẫn bằng thì giữ POI ổn định.
                if (IsBetterPoiCandidate(poi, distanceMeters, bestPoi, bestDistance))
                {
                    bestPoi = poi;
                    bestDistance = distanceMeters;
                }
            }

            // 2. Ổn định POI theo thời gian để tránh nhảy qua lại do GPS rung
            var instantPoi = bestPoi;
            bestPoi = ResolveStablePoi(instantPoi);

            if (bestPoi != null)
            {
                bestDistance = SensorLocation.CalculateDistance(
                    location,
                    new SensorLocation(bestPoi.Latitude, bestPoi.Longitude),
                    DistanceUnits.Kilometers) * 1000;
                if (bestDistance > geofenceSettings.EffectiveRadius(bestPoi.RadiusMeters))
                    bestPoi = null;
            }

            // 3. Cập nhật label geofence trên UI thread
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (bestPoi != null)
                {
                    geofenceLabel.Text = LanguageManager.Get(
                        $"Đã vào vùng geofence: {bestPoi.Name} ({bestDistance:F1}m)",
                        $"Entered geofence: {bestPoi.Name} ({bestDistance:F1}m)",
                        $"已进入地理围栏：{bestPoi.Name} ({bestDistance:F1}m)",
                        $"지오펜스 진입: {bestPoi.Name} ({bestDistance:F1}m)",
                        $"ジオフェンスに入りました: {bestPoi.Name} ({bestDistance:F1}m)",
                        $"Entrée dans la zone : {bestPoi.Name} ({bestDistance:F1}m)");
                    geofenceLabel.TextColor = Color.FromArgb("#00704a");
                }
                else
                {
                    geofenceLabel.Text = LanguageManager.Get(
                        "Chưa vào vùng geofence",
                        "Not inside geofence",
                        "尚未进入地理围栏",
                        "지오펜스 영역 밖",
                        "ジオフェンス外です",
                        "Hors de la zone geofence");
                    geofenceLabel.TextColor = Color.FromArgb("#c8431f");
                }
            });

            // 4. Reset trạng thái các POI không phải bestPoi
            foreach (var poi in geoPois)
            {
                if (!poiStates.ContainsKey(poi.Id))
                    continue;

                var state = poiStates[poi.Id];
                bool isBestPoi = bestPoi != null && poi.Id == bestPoi.Id;

                if (!isBestPoi)
                {
                    state.WasInside = false;
                }
            }

            // 5. Nếu không có POI hợp lệ thì clear chi tiết
            if (bestPoi == null)
            {
                if (!isManualViewingPoi)
                {
                    ClearPoiDetails();
                }
                return;
            }

            if (!poiStates.ContainsKey(bestPoi.Id))
                return;

            var bestState = poiStates[bestPoi.Id];

            // 6. Chỉ trigger khi:
            // - vừa mới bước vào vùng
            // - và đã qua cooldown phát lại
            bool canTrigger =
                !bestState.WasInside &&
                (now - bestState.LastTriggeredAt >= poiReplayCooldown);

            if (!canTrigger)
                return;

            bestState.WasInside = true;
            bestState.LastTriggeredAt = now;
            _ = analytics.TrackEnterPoi(bestPoi.Id);
            isManualViewingPoi = false;

            ShowPoiDetails(bestPoi);

            string message = GetPoiTextByLanguage(bestPoi, currentLanguage);

            try
            {
                await audioManager.EnqueueAsync(new AudioJob
                {
                    PoiId = bestPoi.Id,
                    Language = currentLanguage,
                    Text = message,
                    Priority = bestPoi.Priority,
                    CreatedAt = DateTime.UtcNow
                });

                Debug.WriteLine($"[QUEUE OK] {bestPoi.Name} | lang={currentLanguage}");
            }
            catch (Exception ex)
            {
                HideSpeakingBanner();
                Debug.WriteLine($"[TTS ERROR] {bestPoi.Name}: {ex.Message}");

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    resultLabel.Text = LanguageManager.Get(
                        $"❌ Lỗi thuyết minh: {bestPoi.Name}",
                        $"❌ Narration error: {bestPoi.Name}",
                        $"❌ 讲解错误：{bestPoi.Name}",
                        $"❌ 안내 오류: {bestPoi.Name}",
                        $"❌ 音声案内エラー: {bestPoi.Name}",
                        $"❌ Erreur de narration : {bestPoi.Name}");
                });
            }
        }

        // Công dụng: kiểm tra khi người dùng đang đến gần POI nhưng chưa vào hẳn geofence
        private void CheckNearPoi(SensorLocation location, GeofenceSettings geofenceSettings)
        {
            Poi? bestPoi = null;
            double bestDistance = double.MaxValue;

            foreach (var poi in geoPois)
            {
                if (!IsValidCoordinate(poi.Latitude, poi.Longitude))
                {
                    Debug.WriteLine($"[NEAR SKIP INVALID] {poi.Name} | Lat={poi.Latitude} | Lng={poi.Longitude}");
                    continue;
                }

                // Bỏ qua POI quá xa để đỡ tốn tính toán
                if (Math.Abs(location.Latitude - poi.Latitude) > 0.01 ||
                    Math.Abs(location.Longitude - poi.Longitude) > 0.01)
                {
                    continue;
                }

                double distanceMeters = SensorLocation.CalculateDistance(
                    location,
                    new SensorLocation(poi.Latitude, poi.Longitude),
                    DistanceUnits.Kilometers) * 1000;

                bool isNear = distanceMeters <= geofenceSettings.EffectiveNearRadius(poi.RadiusMeters, poi.NearRadiusMeters);
                bool isInside = distanceMeters <= geofenceSettings.EffectiveRadius(poi.RadiusMeters);

                Debug.WriteLine($"[NEAR] {poi.Name} - {distanceMeters:F1}m | near={isNear} | inside={isInside}");

                // Chỉ tính là "đến gần" khi ở gần nhưng chưa vào hẳn geofence
                if (isNear && !isInside)
                {
                    if (IsBetterPoiCandidate(poi, distanceMeters, bestPoi, bestDistance))
                    {
                        bestPoi = poi;
                        bestDistance = distanceMeters;
                    }
                }
            }

            if (bestPoi != null)
            {
                Debug.WriteLine($"[BEST NEAR] {bestPoi.Name} - {bestDistance:F1}m");
            }

            bool hasBestNearPoi = false;

            foreach (var poi in geoPois)
            {
                if (!poiStates.ContainsKey(poi.Id))
                    continue;

                var state = poiStates[poi.Id];
                bool isBestPoi = bestPoi != null && poi.Id == bestPoi.Id;

                if (isBestPoi)
                {
                    hasBestNearPoi = true;

                    var now = DateTime.Now;
                    var canNotifyNear = now - state.LastNearAlertAt >= nearPoiAlertCooldown;

                    if (!state.WasNear && canNotifyNear)
                    {
                        state.WasNear = true;
                        state.LastNearAlertAt = now;

                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            resultLabel.Text = LanguageManager.Get(
                                $"Bạn đang đến gần: {poi.Name} ({bestDistance:F1}m)",
                                $"You are approaching: {poi.Name} ({bestDistance:F1}m)",
                                $"您正在接近：{poi.Name} ({bestDistance:F1}m)",
                                $"가까워지고 있습니다: {poi.Name} ({bestDistance:F1}m)",
                                $"近づいています: {poi.Name} ({bestDistance:F1}m)",
                                $"Vous approchez de : {poi.Name} ({bestDistance:F1}m)");
                        });
                    }
                }
                else
                {
                    state.WasNear = false;
                }
            }

            // Nếu không gần POI nào thì không giữ text cũ mãi
            if (!hasBestNearPoi)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    resultLabel.Text = LanguageManager.Get(
                        "Đang theo dõi vị trí...",
                        "Tracking location...",
                        "正在追踪位置...",
                        "위치 추적 중...",
                        "位置を追跡中...",
                        "Suivi de la position...");
                });
            }
        }

        // Công dụng: lấy tên POI gần nhất để hiển thị debug/trạng thái
        private string GetNearbyPoiName(SensorLocation location, GeofenceSettings geofenceSettings)
        {
            Poi? nearestPoi = null;
            double nearestDistance = double.MaxValue;

            foreach (var poi in geoPois)
            {
                // ❌ bỏ POI tọa độ sai (như latitude = 160)
                if (!IsValidCoordinate(poi.Latitude, poi.Longitude))
                    continue;

                double distanceMeters = SensorLocation.CalculateDistance(
                    location,
                    new SensorLocation(poi.Latitude, poi.Longitude),
                    DistanceUnits.Kilometers) * 1000;

                if (distanceMeters < nearestDistance)
                {
                    nearestDistance = distanceMeters;
                    nearestPoi = poi;
                }
            }

            // 🔥 QUAN TRỌNG: chỉ hiển thị khi ở gần (ví dụ 80m)
            if (nearestPoi != null && nearestDistance <=
                geofenceSettings.EffectiveNearRadius(nearestPoi.RadiusMeters, nearestPoi.NearRadiusMeters))
            {
                return nearestPoi.Name;
            }

            return "";
        }

        private async Task LoadMapSourceAsync()
        {
            if (isMapReady || mapLoad is not null)
                return;

            var loadId = Guid.NewGuid().ToString("N");
            var readiness = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            mapLoad = (loadId, readiness);
            UpdateMapStatus();

            try
            {
                mapWebView.Source = new HtmlWebViewSource { Html = LeafletHtmlContent.Replace("__MAP_LOAD_ID__", loadId) };
                isMapReady = await readiness.Task.WaitAsync(MapLoadTimeout);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MAP] Không tải được bản đồ: {ex.Message}");
            }
            finally
            {
                mapLoad = null;
                mapLoadFailed = !isMapReady;
                UpdateMapStatus();
            }

            if (isMapReady)
            {
                await PositionMapControlsAsync();
                await RenderMapDataAsync();
                await ApplyLocationToMapAsync();
                if (mapFeatureCount > 0)
                    ShowMapResultText();
            }
        }

        private async void OnMapWebViewNavigated(object? sender, WebNavigatedEventArgs e)
        {
            if (e.Result != WebNavigationResult.Success || mapLoad is not { } load)
                return;

            try
            {
                var status = await mapWebView.EvaluateJavaScriptAsync(
                    "typeof getMapReadiness === 'function' ? getMapReadiness() : ''");
                status = status?.Trim('"');
                if (status == $"{load.Id}:ready")
                    load.Readiness.TrySetResult(true);
                else if (status == $"{load.Id}:failed")
                    load.Readiness.TrySetResult(false);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MAP JS ERROR] {ex.Message}");
            }
        }

        private async void OnRetryMapClicked(object? sender, EventArgs e) => await InitializeData();

        private async void OnMapHeaderSizeChanged(object? sender, EventArgs e) => await PositionMapControlsAsync();

        private Task PositionMapControlsAsync()
        {
            if (centerMapButton is null)
                return Task.CompletedTask;

            var top = Math.Max(101, Math.Ceiling(mapHeader.Height + mapHeader.Margin.Top));
            centerMapButton.Margin = new Thickness(0, top + 103, 16, 0);
            return EvaluateMapScriptAsync(FormattableString.Invariant(
                $"document.documentElement.style.setProperty('--map-controls-top', '{top}px');"));
        }

        private void UpdateMapStatus()
        {
            mapStatusOverlay.IsVisible = !isMapReady;
            retryMapButton.IsVisible = mapLoadFailed && mapLoad is null;
            retryMapButton.Text = LanguageManager.Get("Thử lại", "Retry", "重试", "다시 시도", "再試行", "Réessayer");
            mapStatusLabel.Text = retryMapButton.IsVisible
                ? LanguageManager.Get("Không tải được bản đồ", "Could not load the map",
                    "无法加载地图", "지도를 불러올 수 없습니다", "地図を読み込めません", "Impossible de charger la carte")
                : LanguageManager.Get("Đang tải bản đồ…", "Loading map…",
                    "正在加载地图…", "지도를 불러오는 중…", "地図を読み込み中…", "Chargement de la carte…");
        }

        // Công dụng: di chuyển tâm bản đồ theo vị trí hiện tại của người dùng
        private async Task MoveMapToLocation(double latitude, double longitude)
            => await EvaluateMapScriptAsync($"setView({latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}, 17);");

        // Công dụng: hiển thị marker vị trí hiện tại của người dùng trên bản đồ
        private async Task ShowUserLocation(double latitude, double longitude)
            => await EvaluateMapScriptAsync($"setUserLocation({latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)});");

        // Công dụng: hiển thị marker và tên các POI trên bản đồ
        private async Task ShowPoisOnMap()
        {
            await RenderMapDataAsync();

            var featureCount = geoPois.Count(p => IsValidCoordinate(p.Latitude, p.Longitude));
            mapFeatureCount = featureCount;
            MainThread.BeginInvokeOnMainThread(ShowMapResultText);
        }

        // Công dụng: ghi lại dòng "đã hiển thị N POI" theo ngôn ngữ hiện tại (gọi lại khi đổi ngôn ngữ).
        private int mapFeatureCount = 0;

        private string? lastMapResultText;

        // Chỉ đổi lại nếu label đang đúng là dòng bản đồ (không đè các thông báo trạng thái khác).
        private void RefreshMapResultTextIfShown()
        {
            if (lastMapResultText != null && resultLabel.Text == lastMapResultText)
                ShowMapResultText();
        }

        private void ShowMapResultText()
        {
            if (!isMapReady || mapFeatureCount <= 0)
                return;

            resultLabel.Text = lastMapResultText = LanguageManager.Get(
                $"Đã hiển thị {mapFeatureCount} POI trên bản đồ",
                mapFeatureCount == 1 ? "Displayed 1 POI on the map" : $"Displayed {mapFeatureCount} POIs on the map",
                $"地图上已显示 {mapFeatureCount} 个 POI",
                $"지도에 {mapFeatureCount}개의 POI를 표시했습니다",
                $"地図に {mapFeatureCount} 件のPOIを表示しました",
                mapFeatureCount == 1 ? "1 POI affiché sur la carte" : $"{mapFeatureCount} POI affichés sur la carte");
        }

        // Công dụng: render lại marker để POI gần nhất được highlight trên bản đồ.
        private async Task HighlightNearestPoi()
            => await RenderMapDataAsync();

        // Công dụng: cập nhật card POI gần nhất trên màn map mà không thay đổi logic tracking.
        private void UpdateNearestPoiSummary(Poi? poi, double? distanceMeters)
        {
            if (poi == null)
            {
                nearestPoiNameLabel.Text = LanguageManager.Get(
                    "Chưa xác định quán gần nhất",
                    "Nearest POI not determined",
                    "尚未确定最近 POI",
                    "가장 가까운 POI 미확인",
                    "最寄りPOIは未確認",
                    "POI le plus proche non déterminé");

                nearestDistanceBlock.IsVisible = false;

                nearestStatusBadgeLabel.Text = LanguageManager.Get(
                    "ĐANG CHỜ",
                    "WAITING",
                    "等待中",
                    "대기 중",
                    "待機中",
                    "EN ATTENTE");

                viewNearestPoiButton.IsEnabled = false;
                return;
            }

            nearestPoiNameLabel.Text = string.IsNullOrWhiteSpace(poi.Name)
                ? LanguageManager.Get("Chưa có POI", "No POI", "暂无 POI", "POI 없음", "POIなし", "Aucun POI")
                : poi.Name;

            nearestDistanceBlock.IsVisible = distanceMeters.HasValue;
            nearestPoiDistanceLabel.Text = distanceMeters is double distance ? $"{distance:0} m" : "";

            nearestStatusBadgeLabel.Text = LanguageManager.Get(
                "GẦN NHẤT",
                "NEAREST",
                "最近",
                "가장 가까움",
                "最寄り",
                "LE PLUS PROCHE");

            viewNearestPoiButton.IsEnabled = true;
        }

        // Công dụng: render dữ liệu POI và geofence lên bản đồ WebView.
        private async Task RenderMapDataAsync()
        {
            if (!isMapReady)
                return;

            var settings = GeofenceSettings.Load();
            displayedGeofenceSettings = settings;
            var mapPois = geoPois
                .Where(p => IsValidCoordinate(p.Latitude, p.Longitude))
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    lat = p.Latitude,
                    lng = p.Longitude,
                    radius = settings.EffectiveRadius(p.RadiusMeters),
                    isNearest = nearestPoiCurrent?.Id == p.Id,
                    isSpeaking = narratingPoiId == p.Id
                })
                .ToList();

            var poiJson = JsonSerializer.Serialize(mapPois);
            var jsArgument = JsonSerializer.Serialize(poiJson);
            await EvaluateMapScriptAsync($"renderPois({jsArgument}); renderGeofences({jsArgument});");


        }

        // Công dụng: chạy JavaScript an toàn trên WebView bản đồ khi map đã sẵn sàng.
        private async Task EvaluateMapScriptAsync(string script)
        {
            if (!isMapReady)
                return;

            try
            {
                await mapWebView.EvaluateJavaScriptAsync(script);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MAP JS ERROR] {ex.Message}");
            }
        }

        // Công dụng: lấy nội dung thuyết minh theo ngôn ngữ đang chọn, có fallback về tiếng Việt
        private string GetPoiTextByLanguage(Poi poi, string currentLanguage)
        {
            if (poi == null)
                return "";

            string lang = (currentLanguage ?? "vi").Trim();

            if (poi.Translations != null && poi.Translations.Count > 0)
            {
                var exact = poi.Translations.FirstOrDefault(t =>
                    !string.IsNullOrWhiteSpace(t.Language) &&
                    string.Equals(t.Language.Trim(), lang, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(t.Text));

                if (exact != null)
                    return exact.Text.Trim();

                var vi = poi.Translations.FirstOrDefault(t =>
                    !string.IsNullOrWhiteSpace(t.Language) &&
                    string.Equals(t.Language.Trim(), "vi", StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(t.Text));

                if (vi != null)
                    return vi.Text.Trim();

                var first = poi.Translations.FirstOrDefault(t =>
                    !string.IsNullOrWhiteSpace(t.Text));

                if (first != null)
                    return first.Text.Trim();
            }

            if (!string.IsNullOrWhiteSpace(poi.Description))
                return poi.Description.Trim();

            return "";
        }

        // Công dụng: tải cài đặt đã lưu của app như ngôn ngữ và bán kính geofence
        private void LoadAppSettings()
        {
            currentLanguage = Preferences.Get("app_language", "vi");
        }

        // Công dụng: trả về message hiển thị tương ứng với ngôn ngữ hiện tại
        // Công dụng: tạo thông báo ngôn ngữ hiện tại để hiển thị trên UI.
        private string GetLanguageMessage()
        {
            return currentLanguage switch
            {
                "vi" => "Đã chọn tiếng Việt",
                "en" => "English selected",
                "zh" => "已选择中文",
                "ja" => "日本語を選択しました",
                _ => "Đã chọn tiếng Việt"
            };
        }

        // Công dụng: đổi ngôn ngữ hiện tại và lưu lại vào Preferences
        // Công dụng: lưu ngôn ngữ được chọn và cập nhật lại giao diện.
        private void SetLanguage(string lang)
        {
            currentLanguage = lang;
            Preferences.Set("app_language", lang);
            resultLabel.Text = GetLanguageMessage();
        }

        // Công dụng: xử lý khi trang hiện ra, nạp lại cài đặt và hiển thị ngôn ngữ hiện tại
        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (locationWindow != Window)
            {
                if (locationWindow is not null)
                    locationWindow.Activated -= OnLocationWindowActivated;
                locationWindow = Window;
                if (locationWindow is not null)
                    locationWindow.Activated += OnLocationWindowActivated;
            }

            if (!isInitializing)
            {
                isInitializing = true;
                Dispatcher.Dispatch(() => _ = InitializeData());
            }
            LoadAppSettings();
            ApplyLanguageToUI();
            if (locationRefresh.CurrentCount > 0)
                Dispatcher.Dispatch(() => _ = RefreshLocationAsync(explain: true));
            if (displayedGeofenceSettings != GeofenceSettings.Load())
                _ = RenderMapDataAsync();

            int poiId = Preferences.Get("highlight_poi_id", -1);

            if (poiId != -1)
            {
                HighlightPoiById(poiId);
                Preferences.Remove("highlight_poi_id");
            }
        }

        private async void OnLocationWindowActivated(object? sender, EventArgs e)
        {
            if (locationRefresh.CurrentCount > 0)
                await RefreshLocationAsync();
        }
        // Công dụng: kiểm tra latitude/longitude có nằm trong khoảng hợp lệ không
        // Công dụng: kiểm tra tọa độ có nằm trong giới hạn hợp lệ hay không.
        private bool IsValidCoordinate(double latitude, double longitude)
        {
            return latitude >= -90 && latitude <= 90 &&
                   longitude >= -180 && longitude <= 180;
        }
        // dừng audio đang phát
        // Công dụng: dừng audio queue khi rời khỏi trang map.
        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            audioManager.StopCurrent();
            HideSpeakingBanner();
        }

        // Công dụng: xử lý nút Dừng khi app đang tự phát thuyết minh TTS.
        private void OnStopTtsClicked(object sender, EventArgs e)
        {
            audioManager.StopCurrent();
            HideSpeakingBanner();
        }

        // Công dụng: hiển thị tem ĐANG THUYẾT MINH + tên POI + nút Dừng khi TTS thật sự bắt đầu.
        private void OnPlaybackStarted(AudioJob job, TimeSpan? duration)
        {
            var poiName = geoPois.FirstOrDefault(p => p.Id == job.PoiId)?.Name;
            MainThread.BeginInvokeOnMainThread(() =>
            {
                narrationDuration = duration;
                narratingPoiId = job.PoiId;
                ttsPoiNameLabel.Text = poiName ?? LanguageManager.Get("Quán ăn", "Restaurant", "餐馆", "식당", "飲食店", "Restaurant");
                ttsLanguageLabel.Text = LanguageManager.GetLanguageName(job.Language);
                audioProgressBar.Progress = 0;
                audioProgressBar.IsVisible = audioTimeLabel.IsVisible = duration.HasValue;
                if (duration is TimeSpan total)
                    audioTimeLabel.Text = $"00:00 / {FormatAudioTime(total)}";
                nearestPanel.IsVisible = false;
                ttsBannerBorder.IsVisible = true;
                resultLabel.Text = ttsStampLabel.Text + " · " + ttsPoiNameLabel.Text;
                _ = RenderMapDataAsync();
            });
        }

        private void OnPlaybackProgress(TimeSpan position)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (narrationDuration is not TimeSpan duration)
                    return;
                audioProgressBar.Progress = Math.Clamp(position.TotalSeconds / duration.TotalSeconds, 0, 1);
                audioTimeLabel.Text = $"{FormatAudioTime(position)} / {FormatAudioTime(duration)}";
            });
        }

        private static string FormatAudioTime(TimeSpan time) => $"{(int)time.TotalMinutes:00}:{time.Seconds:00}";

        private void OnPlaybackEnded(AudioJob job, TimeSpan? duration)
        {
            HideSpeakingBanner();
            if (duration is TimeSpan elapsed && elapsed.TotalSeconds >= 1)
                _ = analytics.TrackListen(job.PoiId, (int)elapsed.TotalSeconds);
        }

        private void HideSpeakingBanner()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (!ttsBannerBorder.IsVisible)
                    return;
                narrationDuration = null;
                narratingPoiId = null;
                ttsBannerBorder.IsVisible = false;
                nearestPanel.IsVisible = true;
                if (isTracking)
                    resultLabel.Text = LanguageManager.Get("Đang theo dõi vị trí…", "Tracking location…", "正在跟踪位置…", "위치 추적 중…", "位置を追跡中…", "Suivi de la position…");
                _ = RenderMapDataAsync();
            });
        }

        private async void OnLocationSettingChanged(object? sender, EventArgs e) =>
            await RefreshLocationAsync();

        private async void OnRetryLocationClicked(object? sender, EventArgs e)
        {
            retryLocationButton.IsEnabled = false;
            await RefreshLocationAsync(retry: true);
            retryLocationButton.IsEnabled = true;
        }

        private async void OnProvinceChanged(object? sender, EventArgs e)
        {
            if (provincePicker.SelectedIndex < 0)
                return;

            Provinces.Select(Provinces.All[provincePicker.SelectedIndex]);
            await RefreshLocationAsync();
        }

        private async Task ApplyLocationToMapAsync()
        {
            if (approximateLocation is { IsProvince: false } position)
                await ShowUserLocation(position.Latitude, position.Longitude);
            else
                await EvaluateMapScriptAsync("clearUserLocation();");

            await CenterOnCurrentLocationAsync();
        }

        private Task CenterOnCurrentLocationAsync() =>
            approximateLocation is { } position
                ? EvaluateMapScriptAsync(FormattableString.Invariant(
                    $"centerMap({position.Latitude}, {position.Longitude}, {(position.IsProvince ? 10 : 17)});"))
                : EvaluateMapScriptAsync("centerMap();");

        private async void OnCenterMapClicked(object sender, EventArgs e) => await CenterOnCurrentLocationAsync();

        // Công dụng: hiển thị thông tin POI theo ngôn ngữ hiện tại.
        private void ShowPoiDetails(Poi poi)
        {
            if (poi == null)
                return;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                resultLabel.Text = LanguageManager.Get(
                    $"Đang hiển thị thông tin POI: {poi.Name}",
                    $"Showing POI details: {poi.Name}",
                    $"正在显示 POI 信息：{poi.Name}",
                    $"POI 정보 표시 중: {poi.Name}",
                    $"POI情報を表示中: {poi.Name}",
                    $"Affichage des détails du POI : {poi.Name}");
            });
        }
        // Công dụng: xóa thông tin POI đang hiển thị khi không còn trong vùng geofence.
        private void ClearPoiDetails()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                //poiNameLabel.Text = "Chưa có POI đang hiển thị";
                //poiDescriptionLabel.Text = "Mô tả POI sẽ hiển thị ở đây";
                //poiImage.Source = null;
                //poiImage.IsVisible = false;
            });
        }
        // Công dụng: mở trang chi tiết cho POI gần nhất đang được xác định.
        private async void OnViewNearestPoiClicked(object sender, EventArgs e)
        {
            var poi = nearestPoiCurrent;
            if (poi == null)
            {
                await DisplayAlert(
                    LanguageManager.Get("Thông báo", "Notice", "通知", "알림", "お知らせ", "Notification"),
                    LanguageManager.Get(
                        "Chưa xác định được POI gần nhất.",
                        "Nearest POI has not been determined yet.",
                        "尚未确定最近的 POI。",
                        "가장 가까운 POI가 아직 확인되지 않았습니다.",
                        "最寄りのPOIがまだ特定されていません。",
                        "Le POI le plus proche n'a pas encore été déterminé."),
                    "OK");
                return;
            }

            double? distanceMeters = null;

            var currentLocation = await LocationProvider.GetApproximateLocationAsync();
            if (currentLocation != null)
            {
                distanceMeters = currentLocation.DistanceToMeters(poi.Latitude, poi.Longitude);
            }

            isManualViewingPoi = true;
            await Navigation.PushAsync(new PoiInfoPage(poi, distanceMeters));
        }
        //quet qr
        // Công dụng: mở màn hình quét QR sau khi kiểm tra quyền camera.
        private async void OnScanQrClicked(object sender, EventArgs e)
        {
            try
            {
                var cameraStatus = await Permissions.RequestAsync<Permissions.Camera>();

                if (cameraStatus != PermissionStatus.Granted)
                {
                    await DisplayAlert(
                        LanguageManager.Get("Lỗi", "Error", "错误", "오류", "エラー", "Erreur"),
                        LanguageManager.Get(
                            "Bạn chưa cấp quyền camera",
                            "Camera permission has not been granted",
                            "您尚未授予相机权限",
                            "카메라 권한이 허용되지 않았습니다",
                            "カメラ権限が許可されていません",
                            "L'autorisation de la caméra n'a pas été accordée"),
                        "OK");
                    return;
                }

                await Navigation.PushModalAsync(new QrScannerPage());
            }
            catch (Exception ex)
            {
                await DisplayAlert(
                    LanguageManager.Get("Lỗi", "Error", "错误", "오류", "エラー", "Erreur"),
                    LanguageManager.Get(
                        $"Không mở được màn hình quét QR: {ex.Message}",
                        $"Cannot open QR scanner screen: {ex.Message}",
                        $"无法打开二维码扫描界面：{ex.Message}",
                        $"QR 스캔 화면을 열 수 없습니다: {ex.Message}",
                        $"QRスキャン画面を開けません: {ex.Message}",
                        $"Impossible d'ouvrir l'écran de scan QR : {ex.Message}"),
                    "OK");
            }
        }
        // Công dụng: highlight POI được chọn từ tab danh sách và đưa bản đồ tới đúng vị trí.
        private void HighlightPoiById(int poiId)
        {
            var poi = geoPois.FirstOrDefault(p => p.Id == poiId);
            if (poi == null)
                return;

            Debug.WriteLine($"[HIGHLIGHT] {poi.Name}");

            // 🔥 Gán lại POI đang chọn thành nearest
            nearestPoiId = poi.Id;
            nearestPoiCurrent = poi;
            UpdateNearestPoiSummary(poi, null);

            // 🔥 Gọi lại hàm highlight sẵn có
            _ = HighlightNearestPoi();
            _ = MoveMapToLocation(poi.Latitude, poi.Longitude);
        }
        // Công dụng: áp dụng ngôn ngữ đang chọn cho các thành phần UI chính của trang map.
        private void ApplyLanguageToUI()
        {
            provincePicker.Title = LocalizationHelper.ChooseProvince;
            SemanticProperties.SetDescription(provincePicker, provincePicker.Title);
            retryLocationButton.Text = LocalizationHelper.RetryLocation;
            UpdateMapStatus();
            RefreshMapResultTextIfShown();
            tourMapTitleLabel.Text = UiText.TourMap;
            mapYouLabel.Text = UiText.You;
            mapNearestLabel.Text = LanguageManager.Get("Quán", "Places", "餐馆", "식당", "飲食店", "Restaurants");
            mapRadiusLabel.Text = LanguageManager.Get("◌ Bán kính", "◌ Radius", "◌ 半径", "◌ 반경", "◌ 半径", "◌ Rayon");
            nearestPoiTitleLabel.Text = LanguageManager.Get("Quán gần nhất", "Nearest place", "最近的餐馆", "가장 가까운 식당", "最寄りの飲食店", "Restaurant le plus proche");
            distanceCaptionLabel.Text = LanguageManager.Get("cách bạn", "from you", "距离您", "현재 위치에서", "現在地から", "de vous");
            Title = LanguageManager.Get("Bản đồ", "Map", "地图", "지도", "地図", "Carte");
            ttsStampLabel.Text = LanguageManager.Get("ĐANG THUYẾT MINH", "NARRATING", "正在讲解", "안내 중", "音声案内中", "LECTURE EN COURS");
            stopTtsButton.Text = LanguageManager.Get("■ Dừng", "■ Stop", "■ 停止", "■ 중지", "■ 停止", "■ Arrêter");

            scanQrButton.Text = LanguageManager.Get(
                "Quét QR",
                "Scan QR",
                "扫描二维码",
                "QR 스캔",
                "QRをスキャン",
                "Scanner le QR");

            viewNearestPoiButton.Text = LanguageManager.Get(
                "Xem chi tiết quán",
                "View nearest POI details",
                "查看最近兴趣点详情",
                "가장 가까운 POI 상세 보기",
                "最寄りPOIの詳細を見る",
                "Voir le POI le plus proche");

            if (string.IsNullOrWhiteSpace(locationLabel.Text) || locationLabel.Text == "Chưa có vị trí")
            {
                locationLabel.Text = LanguageManager.Get(
                    "Chưa có vị trí",
                    "No location yet",
                    "暂无位置",
                    "위치 정보 없음",
                    "位置情報がありません",
                    "Aucune position");
            }

            if (string.IsNullOrWhiteSpace(resultLabel.Text) || resultLabel.Text == "Chưa tải POI")
            {
                resultLabel.Text = LanguageManager.Get(
                    "Chưa tải POI",
                    "POIs not loaded",
                    "尚未加载 POI",
                    "POI가 아직 로드되지 않음",
                    "POIはまだ読み込まれていません",
                    "POI non chargés");
            }

            if (string.IsNullOrWhiteSpace(geofenceLabel.Text) || geofenceLabel.Text == "Chưa vào vùng geofence")
            {
                geofenceLabel.Text = LanguageManager.Get(
                    "Chưa vào vùng geofence",
                    "Not inside geofence",
                    "尚未进入地理围栏",
                    "지오펜스 영역 밖",
                    "ジオフェンス外です",
                    "Hors de la zone geofence");
            }

            UpdateNearestPoiSummary(nearestPoiCurrent, null);
        }
        // Công dụng: so sánh ứng viên POI theo Priority, khoảng cách, rồi ưu tiên POI đang ổn định để tránh nhảy liên tục.
        private bool IsBetterPoiCandidate(Poi candidate, double candidateDistance, Poi? currentBest, double currentBestDistance)
        {
            if (currentBest == null)
            {
                return true;
            }

            if (candidate.Priority != currentBest.Priority)
            {
                return candidate.Priority > currentBest.Priority;
            }

            const double sameDistanceToleranceMeters = 3;
            var distanceDelta = candidateDistance - currentBestDistance;
            if (Math.Abs(distanceDelta) > sameDistanceToleranceMeters)
            {
                return candidateDistance < currentBestDistance;
            }

            if (stablePoiId.HasValue)
            {
                if (candidate.Id == stablePoiId.Value && currentBest.Id != stablePoiId.Value)
                {
                    return true;
                }

                if (currentBest.Id == stablePoiId.Value && candidate.Id != stablePoiId.Value)
                {
                    return false;
                }
            }

            return candidate.Id < currentBest.Id;
        }

        // Công dụng: chọn POI ổn định theo thời gian, tránh nhảy liên tục giữa 2 POI
        private Poi? ResolveStablePoi(Poi? candidatePoi)
        {
            var now = DateTime.Now;

            // Không có ứng viên nào
            if (candidatePoi == null)
            {
                pendingPoiId = null;
                pendingPoiSince = DateTime.MinValue;
                stablePoiId = null;
                return null;
            }

            // Nếu chưa có POI ổn định thì nhận luôn
            if (stablePoiId == null)
            {
                stablePoiId = candidatePoi.Id;
                pendingPoiId = null;
                pendingPoiSince = DateTime.MinValue;
                return candidatePoi;
            }

            // Nếu ứng viên hiện tại chính là POI đang ổn định thì giữ nguyên
            if (candidatePoi.Id == stablePoiId.Value)
            {
                pendingPoiId = null;
                pendingPoiSince = DateTime.MinValue;
                return candidatePoi;
            }

            var currentStablePoi = geoPois.FirstOrDefault(p => p.Id == stablePoiId.Value);
            if (currentStablePoi != null && candidatePoi.Priority > currentStablePoi.Priority)
            {
                stablePoiId = candidatePoi.Id;
                pendingPoiId = null;
                pendingPoiSince = DateTime.MinValue;
                return candidatePoi;
            }

            // Nếu là POI mới, bắt đầu đếm thời gian chờ đổi
            if (pendingPoiId == null || pendingPoiId.Value != candidatePoi.Id)
            {
                pendingPoiId = candidatePoi.Id;
                pendingPoiSince = now;

                // Tạm thời vẫn giữ POI cũ
                return geoPois.FirstOrDefault(p => p.Id == stablePoiId.Value);
            }

            // Nếu POI mới giữ ưu thế đủ lâu thì đổi sang nó
            if (now - pendingPoiSince >= poiSwitchDelay)
            {
                stablePoiId = candidatePoi.Id;
                pendingPoiId = null;
                pendingPoiSince = DateTime.MinValue;
                return candidatePoi;
            }

            // Chưa đủ lâu -> vẫn giữ POI cũ
            return geoPois.FirstOrDefault(p => p.Id == stablePoiId.Value);
        }

    }
}
