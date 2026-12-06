using FoodGuideApp.Services;

namespace FoodGuideApp;

public partial class LocationPermissionPage : ContentPage
{
    private readonly TaskCompletionSource<bool> choice = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool closing;

    public LocationPermissionPage()
    {
        InitializeComponent();
        stepLabel.Text = LanguageManager.Get("QUYỀN VỊ TRÍ", "LOCATION PERMISSION", "位置权限", "위치 권한", "位置情報の許可", "AUTORISATION DE LOCALISATION");
        permissionTitle.Text = LanguageManager.Get("Cho phép truy cập vị trí", "Allow location access", "允许访问位置",
            "위치 접근 허용", "位置情報へのアクセスを許可", "Autoriser l’accès à la position");
        permissionIntro.Text = LanguageManager.Get(
            "Food Guide dùng vị trí của bạn để hướng dẫn tham quan ẩm thực.",
            "Food Guide uses your location to guide you on food tours.",
            "Food Guide 使用您的位置提供美食游览指引。",
            "Food Guide는 미식 투어 안내에 위치를 사용합니다.",
            "Food Guideはグルメツアーの案内に現在地を使用します。",
            "Food Guide utilise votre position pour vous guider lors des circuits gourmands.");
        playBenefit.Text = LanguageManager.Get("Tự phát thuyết minh khi bạn đến gần quán", "Play narration when you approach a place",
            "靠近餐馆时播放讲解", "식당에 가까워지면 안내를 재생합니다", "飲食店に近づくと解説を再生", "Écouter le commentaire en approchant");
        nearestBenefit.Text = LanguageManager.Get("Giúp tìm các tour gần bạn", "Help find tours near you",
            "帮助查找附近的路线", "가까운 투어 찾기 지원", "近くのツアー探しに利用", "Vous aider à trouver des circuits à proximité");
        controlBenefit.Text = LanguageManager.Get("Bạn có thể tắt vị trí trong Cài đặt", "You can turn location off in Settings",
            "可在设置中关闭定位", "설정에서 위치 사용을 끌 수 있습니다", "設定で位置情報をオフにできます",
            "Vous pouvez désactiver la localisation dans les paramètres");
        allowButton.Text = LanguageManager.Get("Cho phép vị trí", "Allow location", "允许定位", "위치 허용", "位置情報を許可", "Autoriser la localisation");
        laterButton.Text = LanguageManager.Get("Để sau", "Later", "稍后", "나중에", "あとで", "Plus tard");
    }

    public Task<bool> Choice => choice.Task;

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (!closing)
            choice.TrySetResult(false);
    }

    private async void OnAllowClicked(object sender, EventArgs e) => await CloseAsync(true);

    private async void OnLaterClicked(object sender, EventArgs e) => await CloseAsync(false);

    private async Task CloseAsync(bool accepted)
    {
        if (closing)
            return;
        closing = true;
        try
        {
            await Navigation.PopModalAsync();
        }
        finally
        {
            choice.TrySetResult(accepted);
        }
    }
}
