using FoodGuideApp.Models;
using FoodGuideApp.Services;

namespace FoodGuideApp;

public partial class TourPage : ContentPage
{
    private readonly TourApiService tourApi = new();
    private CancellationTokenSource? activeLoad;
    private string? loadingLanguage;
    private string? displayedLanguage;

    public TourPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        pageTitleLabel.Text = Title = LanguageManager.Get("Tour", "Tours", "旅游", "투어", "ツアー", "Circuits");
        tourSubtitleLabel.Text = UiText.TourSubtitle;
        retryTourButton.Text = LanguageManager.Get("Thử lại", "Retry", "重试", "다시 시도", "再試行", "Réessayer");
        await LoadToursAsync();
    }

    private async Task LoadToursAsync()
    {
        var language = LanguageManager.CurrentLanguage;
        if (activeLoad is not null && loadingLanguage == language)
            return;

        activeLoad?.Cancel();
        using var load = new CancellationTokenSource();
        activeLoad = load;
        loadingLanguage = language;
        if (displayedLanguage != language)
        {
            tourCollectionView.ItemsSource = null;
            tourCountStamp.IsVisible = false;
        }

        tourLoading.IsRunning = tourLoading.IsVisible = tourCollectionView.ItemsSource is null;
        if (tourLoading.IsVisible)
            tourEmptyCard.IsVisible = false;

        try
        {
            var cached = await tourApi.GetCachedToursAsync(language);
            if (load.IsCancellationRequested || language != LanguageManager.CurrentLanguage)
                return;

            if (cached is not null)
                ShowTours(cached, language);

            var location = await LocationProvider.GetApproximateLocationAsync();
            if (load.IsCancellationRequested || language != LanguageManager.CurrentLanguage)
                return;

            var tours = await tourApi.RefreshToursAsync(language, load.Token, location);
            if (load.IsCancellationRequested || language != LanguageManager.CurrentLanguage)
                return;

            if (tours is not null)
            {
                ShowTours(tours, language);
            }
            else if (tourCollectionView.ItemsSource is null)
            {
                noTourDataLabel.Text = LanguageManager.Get("Không tải được danh sách tour", "Could not load tours",
                    "无法加载路线", "투어를 불러올 수 없습니다", "ツアーを読み込めません", "Impossible de charger les circuits");
                retryTourButton.IsVisible = tourEmptyCard.IsVisible = true;
            }
        }
        finally
        {
            if (ReferenceEquals(activeLoad, load))
            {
                activeLoad = null;
                tourLoading.IsRunning = tourLoading.IsVisible = false;
            }
        }
    }

    private void ShowTours(IReadOnlyList<Tour> tours, string language)
    {
        displayedLanguage = language;
        tourLoading.IsRunning = tourLoading.IsVisible = false;
        var isGrouped = tours.Any(tour => tour.DistanceGroup is not null);
        if (tourCollectionView.IsGrouped != isGrouped)
        {
            tourCollectionView.ItemsSource = null;
            tourCollectionView.IsGrouped = isGrouped;
        }

        tourCollectionView.ItemsSource = isGrouped
            ? tours.GroupBy(tour => tour.DistanceGroup).Select(group => new TourGroup(group.Key switch
            {
                "near" => LocalizationHelper.NearTours,
                "region" => LocalizationHelper.RegionalTours,
                _ => LocalizationHelper.OtherTours
            }, group)).ToList()
            : tours;
        tourCountStamp.IsVisible = tours.Count > 0;
        var count = tours.Count;
        tourCountLabel.Text = LanguageManager.Get($"{count} TOUR", count == 1 ? "1 TOUR" : $"{count} TOURS",
            $"{count} 条路线", $"{count}개 투어", $"{count} 件のツアー", count == 1 ? "1 CIRCUIT" : $"{count} CIRCUITS");
        noTourDataLabel.Text = UiText.NoTourData;
        retryTourButton.IsVisible = false;
        tourEmptyCard.IsVisible = tours.Count == 0;
    }

    private async void OnRetryTourClicked(object sender, EventArgs e) => await LoadToursAsync();

    private async void OnTourSelected(object sender, SelectionChangedEventArgs e)
    {
        if (displayedLanguage != LanguageManager.CurrentLanguage || e.CurrentSelection.FirstOrDefault() is not Tour tour)
            return;
        ((CollectionView)sender).SelectedItem = null;
        await Navigation.PushAsync(new TourDetailPage(tour));
    }
}

internal sealed class TourGroup(string title, IEnumerable<Tour> tours) : List<Tour>(tours)
{
    public string Title { get; } = title;
}
