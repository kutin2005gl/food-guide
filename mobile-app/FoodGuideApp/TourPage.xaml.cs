using FoodGuideApp.Models;
using FoodGuideApp.Services;

namespace FoodGuideApp;

public partial class TourPage : ContentPage
{
    private readonly TourApiService tourApi = new();
    private bool loading;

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
        if (loading)
            return;
        loading = true;
        tourLoading.IsRunning = tourLoading.IsVisible = tourCollectionView.ItemsSource is null;
        if (tourLoading.IsVisible)
            tourEmptyCard.IsVisible = false;

        try
        {
            var cached = await tourApi.GetCachedToursAsync();
            if (cached is not null)
                ShowTours(cached);

            var tours = await tourApi.RefreshToursAsync();
            if (tours is not null)
            {
                ShowTours(tours);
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
            loading = tourLoading.IsRunning = tourLoading.IsVisible = false;
        }
    }

    private void ShowTours(IReadOnlyList<Tour> tours)
    {
        tourLoading.IsRunning = tourLoading.IsVisible = false;
        tourCollectionView.ItemsSource = tours;
        tourCountStamp.IsVisible = tours.Count > 0;
        tourCountLabel.Text = LanguageManager.Get($"{tours.Count} TOUR", $"{tours.Count} TOURS",
            $"{tours.Count} 条路线", $"{tours.Count}개 투어", $"{tours.Count} 件のツアー", $"{tours.Count} CIRCUITS");
        noTourDataLabel.Text = UiText.NoTourData;
        retryTourButton.IsVisible = false;
        tourEmptyCard.IsVisible = tours.Count == 0;
    }

    private async void OnRetryTourClicked(object sender, EventArgs e) => await LoadToursAsync();

    private async void OnTourSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Tour tour)
            return;
        ((CollectionView)sender).SelectedItem = null;
        await Navigation.PushAsync(new TourDetailPage(tour));
    }
}
