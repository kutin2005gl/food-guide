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
            "Food Guide dùng GPS để biết khi bạn đến gần một quán trên phố Vĩnh Khánh.",
            "Food Guide uses GPS to tell when you approach a restaurant on Vĩnh Khánh Street.",
            "Food Guide 使用 GPS 判断您何时靠近永庆街的餐馆。",
            "Food Guide는 GPS로 빈칸 거리의 식당에 가까워졌는지 확인합니다.",
            "Food GuideはGPSでヴィンカイン通りの飲食店に近づいたことを検知します。",
            "Food Guide utilise le GPS pour détecter votre arrivée près d’un restaurant de la rue Vĩnh Khánh.");
        playBenefit.Text = LanguageManager.Get("Tự phát thuyết minh khi bạn đến gần quán", "Play narration when you approach a place",
            "靠近餐馆时播放讲解", "식당에 가까워지면 안내를 재생합니다", "飲食店に近づくと解説を再生", "Écouter le commentaire en approchant");
        nearestBenefit.Text = LanguageManager.Get("Hiện quán gần nhất và khoảng cách tới quán", "Show the nearest place and its distance",
            "显示最近的餐馆及距离", "가장 가까운 식당과 거리를 표시합니다", "最寄りの飲食店と距離を表示", "Afficher le restaurant le plus proche et sa distance");
        controlBenefit.Text = LanguageManager.Get("Bạn có thể tắt GPS trên bản đồ bất cứ lúc nào", "Turn GPS off from the map at any time",
            "可随时在地图中关闭 GPS", "지도에서 언제든 GPS를 끌 수 있습니다", "地図からいつでもGPSをオフにできます",
            "Désactivez le GPS à tout moment depuis la carte");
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
