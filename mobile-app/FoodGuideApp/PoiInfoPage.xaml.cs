using FoodGuideApp.Models;
using FoodGuideApp.Services;

namespace FoodGuideApp;

public partial class PoiInfoPage : ContentPage
{
    private readonly Poi poi;
    private readonly double? distanceMeters;
    private readonly AnalyticsService analytics = new();
    private CancellationTokenSource? playback;
    private string narrationLanguage;
    private bool mapLoaded;

    public PoiInfoPage(Poi poi, double? distanceMeters = null)
    {
        InitializeComponent();
        detailMap.Navigating += MapNavigation.OpenExternalLink;
        this.poi = poi;
        this.distanceMeters = distanceMeters;
        narrationLanguage = LanguageManager.CurrentLanguage;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        DisplayPlace();
        if (playback is null)
            SetReadyStatus();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        playback?.Cancel();
    }

    private void DisplayPlace()
    {
        Title = poiNameLabel.Text = poi.Name;
        var image = PoiNavigationService.CreateCachedImageSource(poi.ImageUrl);
        poiImage.Source = image;
        poiImage.IsVisible = image is not null;
        placeholderStamp.IsVisible = image is null;
        photoHintLabel.Text = LanguageManager.Get("ẢNH MINH HOẠ", "ILLUSTRATION", "示意图", "예시 이미지", "イラスト", "ILLUSTRATION");

        var radius = GeofenceSettings.Load().EffectiveRadius(poi.RadiusMeters);
        var hasPosition = PlaceMapPoint.HasCoordinates(poi.Latitude, poi.Longitude);
        distanceStamp.IsVisible = distanceMeters.HasValue;
        if (distanceMeters is double distance)
        {
            poiDistanceLabel.Text = LanguageManager.Get(
                $"Cách {distance:0.#} m", $"{distance:0.#} m away", $"距离 {distance:0.#} 米",
                $"거리 {distance:0.#}m", $"距離 {distance:0.#}m", $"À {distance:0.#} m");
        }

        radiusStamp.IsVisible = positionSection.IsVisible = hasPosition;
        rangeStamp.IsVisible = hasPosition && distanceMeters.HasValue;
        if (hasPosition)
        {
            radiusLabel.Text = $"◌ {radius:0.#} m";
            coordinatesLabel.Text = FormattableString.Invariant($"{poi.Latitude:0.0000}, {poi.Longitude:0.0000}");
            rangeLabel.Text = distanceMeters <= radius
                ? LanguageManager.Get("TRONG BÁN KÍNH", "IN RANGE", "在范围内", "범위 안", "範囲内", "DANS LE RAYON")
                : LanguageManager.Get("NGOÀI BÁN KÍNH", "OUT OF RANGE", "超出范围", "범위 밖", "範囲外", "HORS DU RAYON");
            if (!mapLoaded)
            {
                mapLoaded = true;
                detailMap.Source = PlaceMap.Create([new(1, poi.Name, poi.Latitude, poi.Longitude, radius)]);
            }
        }

        narrationAudioTitleLabel.Text = UiText.NarrationAudio;
        descriptionTitleLabel.Text = UiText.Description;
        positionTitleLabel.Text = LanguageManager.Get("Vị trí và bán kính", "Location and radius", "位置与半径",
            "위치 및 반경", "位置と半径", "Position et rayon");
        replayButton.Text = LanguageManager.Get("▶ Nghe thuyết minh", "▶ Listen", "▶ 收听讲解",
            "▶ 안내 듣기", "▶ 解説を聞く", "▶ Écouter");
        stopButton.Text = LanguageManager.Get("■ Dừng", "■ Stop", "■ 停止", "■ 중지", "■ 停止", "■ Arrêter");
        audioLanguageLabel.Text = LanguageManager.Get("Ngôn ngữ thuyết minh", "Narration language", "讲解语言",
            "안내 언어", "解説言語", "Langue du commentaire");
        UpdateLanguageOptions();
    }

    private void UpdateLanguageOptions()
    {
        var languages = (poi.Translations ?? []).Where(t => !string.IsNullOrWhiteSpace(t.Text) && !string.IsNullOrWhiteSpace(t.Language))
            .Select(t => t.Language.Trim().ToLowerInvariant()).Distinct().ToList();
        audioLanguages.Children.Clear();
        audioLanguages.IsVisible = audioLanguageLabel.IsVisible = languages.Count > 0;

        var styles = Application.Current!.Resources;
        foreach (var language in languages)
        {
            var selected = language == narrationLanguage;
            var button = new Button
            {
                Text = LanguageManager.GetLanguageName(language),
                Style = (Style)styles["SecondaryButton"],
                BackgroundColor = (Color)styles[selected ? "Ink" : "Surface"],
                TextColor = (Color)styles[selected ? "Surface" : "Ink"],
                Margin = new Thickness(0, 0, 8, 6),
                Padding = new Thickness(10, 4),
                IsEnabled = playback is null
            };
            button.Clicked += (_, _) =>
            {
                narrationLanguage = language;
                SetReadyStatus();
                UpdateLanguageOptions();
            };
            audioLanguages.Children.Add(button);
        }

        poiDescriptionLabel.Text = PoiNavigationService.GetPoiTextByLanguage(poi, narrationLanguage);
        descriptionSection.IsVisible = !string.IsNullOrWhiteSpace(poiDescriptionLabel.Text);
    }

    private void SetReadyStatus() => audioStatusLabel.Text = LanguageManager.Get(
        "SẴN SÀNG", "READY", "就绪", "준비됨", "準備完了", "PRÊT");

    private async void OnReplayClicked(object sender, EventArgs e)
    {
        if (playback is not null)
            return;

        using var request = new CancellationTokenSource();
        playback = request;
        var language = narrationLanguage;
        var narration = PoiNavigationService.GetPoiTextByLanguage(poi, language);
        replayButton.IsEnabled = false;
        stopButton.IsVisible = true;
        audioLanguages.IsEnabled = false;
        audioStatusLabel.Text = LanguageManager.Get("ĐANG TẢI…", "LOADING…", "正在加载…", "로드 중…", "読み込み中…", "CHARGEMENT…");

        try
        {
            var service = Handler?.MauiContext?.Services.GetRequiredService<NarrationPlaybackService>()
                ?? throw new InvalidOperationException("Narration service is unavailable.");
            var result = await service.PlayAsync(poi.Id, language, narration, _ =>
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (!request.IsCancellationRequested)
                        audioStatusLabel.Text = LanguageManager.Get("ĐANG PHÁT", "PLAYING", "正在播放", "재생 중", "再生中", "LECTURE");
                }), null, request.Token);

            audioStatusLabel.Text = result.Status switch
            {
                NarrationStatus.Completed => LanguageManager.Get("ĐÃ PHÁT XONG", "FINISHED", "播放完成", "재생 완료", "再生完了", "TERMINÉ"),
                NarrationStatus.Stopped => LanguageManager.Get("ĐÃ DỪNG", "STOPPED", "已停止", "중지됨", "停止", "ARRÊTÉ"),
                NarrationStatus.Unavailable => LanguageManager.Get("CHƯA CÓ BÀI ĐỌC", "NO NARRATION", "暂无讲解", "안내 없음", "解説なし", "SANS COMMENTAIRE"),
                _ => AudioErrorText()
            };
            var seconds = (int)result.Played.TotalSeconds;
            if (seconds >= 1)
                _ = analytics.TrackListen(poi.Id, seconds);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AUDIO] {ex}");
            audioStatusLabel.Text = AudioErrorText();
        }
        finally
        {
            playback = null;
            replayButton.IsEnabled = audioLanguages.IsEnabled = true;
            stopButton.IsVisible = false;
        }
    }

    private static string AudioErrorText() => LanguageManager.Get(
        "LỖI ÂM THANH", "AUDIO ERROR", "音频错误", "오디오 오류", "音声エラー", "ERREUR AUDIO");

    private void OnStopClicked(object sender, EventArgs e) => playback?.Cancel();

    private async void OnBackClicked(object sender, EventArgs e) => await Navigation.PopAsync();
}
