using FoodGuideApp.Services;
using Microsoft.Maui.Storage;

namespace FoodGuideApp;

public partial class SettingsPage : ContentPage
{
    private string selectedLanguage = "vi";

    // Công dụng: khởi tạo giao diện cài đặt và nạp cấu hình đã lưu.
    public SettingsPage()
    {
        InitializeComponent();
        LoadSettings();
        ApplyLanguageToUI();
    }

    // Công dụng: làm mới lựa chọn ngôn ngữ và bán kính mỗi khi mở lại trang cài đặt.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadSettings();
        ApplyLanguageToUI();
    }

    // Công dụng: đọc ngôn ngữ và bán kính geofence từ Preferences để đồng bộ UI.
    private void LoadSettings()
    {
        selectedLanguage = Preferences.Get("app_language", "vi");

        var settings = GeofenceSettings.Load();
        radiusEntry.Text = GeofenceSettings.LoadSavedRadius().ToString("0.##");
        perPoiRadiusButton.IsChecked = !settings.CustomRadius.HasValue;
        customRadiusButton.IsChecked = settings.CustomRadius.HasValue;

        viRadioButton.IsChecked = selectedLanguage == "vi";
        enRadioButton.IsChecked = selectedLanguage == "en";
        zhRadioButton.IsChecked = selectedLanguage == "zh";
        koRadioButton.IsChecked = selectedLanguage == "ko";
        jaRadioButton.IsChecked = selectedLanguage == "ja";
        frRadioButton.IsChecked = selectedLanguage == "fr";

        UpdateLanguageCards();
    }

    // Công dụng: áp dụng toàn bộ chữ trên trang Settings theo ngôn ngữ đang chọn.
    private void ApplyLanguageToUI()
    {
        Title = LanguageManager.Get(
            "Cài đặt",
            "Settings",
            "设置",
            "설정",
            "設定",
            "Paramètres"
        );

        titleLabel.Text = LanguageManager.Get(
            "Cài đặt",
            "Settings",
            "设置",
            "설정",
            "設定",
            "Paramètres"
        );

        subTitleLabel.Text = LanguageManager.Get(
            "Tùy chỉnh ngôn ngữ và bán kính geofence cho ứng dụng",
            "Customize language and geofence radius",
            "自定义语言和地理围栏半径",
            "언어 및 지오펜스 반경 설정",
            "言語とジオフェンス半径を設定",
            "Personnaliser la langue et le rayon"
        );

        languageTitleLabel.Text = LanguageManager.Get(
            "Ngôn ngữ",
            "Language",
            "语言",
            "언어",
            "言語",
            "Langue"
        );

        languageDescLabel.Text = LanguageManager.Get(
            "Chọn ngôn ngữ hiển thị / thuyết minh",
            "Choose display / narration language",
            "选择显示 / 讲解语言",
            "표시 / 음성 안내 언어 선택",
            "表示 / 音声案内の言語を選択",
            "Choisir la langue d'affichage / narration"
        );

        radiusTitleLabel.Text = LanguageManager.Get(
            "Bán kính geofence",
            "Geofence radius",
            "地理围栏半径",
            "지오펜스 반경",
            "ジオフェンス半径",
            "Rayon de géorepérage"
        );

        radiusHintLabel.Text = LanguageManager.Get(
            "Chỉnh nhẹ khoảng cách kích hoạt thuyết minh khi đến gần POI",
            "Fine-tune the distance that triggers narration near a POI",
            "微调接近 POI 时触发语音讲解的距离",
            "POI에 가까워졌을 때 음성 안내를 시작할 거리를 조정하세요",
            "POIに近づいたときに案内を開始する距離を調整します",
            "Ajuster la distance qui déclenche la narration près d'un POI"
        );

        saveButton.Text = LanguageManager.Get(
            "Lưu cài đặt",
            "Save settings",
            "保存设置",
            "설정 저장",
            "設定を保存",
            "Enregistrer les paramètres"
        );

        statusLabel.Text = LanguageManager.Get(
            "Chưa có thay đổi",
            "No changes yet",
            "尚未更改",
            "변경 사항 없음",
            "変更なし",
            "Aucun changement"
        );
    }

    // Công dụng: nhận thay đổi từ RadioButton và cập nhật lựa chọn ngôn ngữ hiện tại.
    private void OnLanguageChecked(object sender, CheckedChangedEventArgs e)
    {
        if (!e.Value)
            return;

        if (sender is RadioButton radio && radio.Value != null)
        {
            selectedLanguage = radio.Value.ToString() ?? "vi";
            UpdateLanguageCards();
        }
    }

    // Công dụng: cho phép chạm vào cả card ngôn ngữ để chọn nhanh.
    private void OnLanguageOptionTapped(object sender, TappedEventArgs e)
    {
        // Với TapGestureRecognizer, sender là View chứa nó; tham số nằm ở e.Parameter.
        if (e.Parameter is string language)
        {
            SelectLanguage(language);
        }
    }

    // Công dụng: đồng bộ radio và card khi người dùng chọn một ngôn ngữ.
    private void SelectLanguage(string language)
    {
        selectedLanguage = language;

        viRadioButton.IsChecked = selectedLanguage == "vi";
        enRadioButton.IsChecked = selectedLanguage == "en";
        zhRadioButton.IsChecked = selectedLanguage == "zh";
        koRadioButton.IsChecked = selectedLanguage == "ko";
        jaRadioButton.IsChecked = selectedLanguage == "ja";
        frRadioButton.IsChecked = selectedLanguage == "fr";

        UpdateLanguageCards();
    }

    // Công dụng: lưu ngôn ngữ và chế độ bán kính vào Preferences.
    private async void OnSaveSettingsClicked(object sender, EventArgs e)
    {
        double? customRadius = null;
        if (customRadiusButton.IsChecked)
        {
            if (!double.TryParse(radiusEntry.Text, out double radius) || !GeofenceSettings.IsValidRadius(radius))
            {
                await DisplayAlert("Bán kính tuỳ chỉnh", "Vui lòng nhập bán kính từ 10 đến 200 mét.", "OK");
                return;
            }

            customRadius = radius;
        }

        Preferences.Set("app_language", selectedLanguage);
        GeofenceSettings.Save(customRadius);

        ApplyLanguageToUI();
        UpdateLanguageCards();
        (Shell.Current as AppShell)?.RefreshTabTitles();

        statusLabel.Text = customRadius is double savedRadius
            ? $"Đã lưu bán kính tuỳ chỉnh {savedRadius:0.##} m."
            : "Đã lưu bán kính theo từng quán.";
    }

    // Công dụng: cập nhật màu viền/nền để thấy rõ ngôn ngữ đang được chọn.
    private void UpdateLanguageCards()
    {
        ApplyLanguageCardStyle(langViBorder, selectedLanguage == "vi");
        ApplyLanguageCardStyle(langEnBorder, selectedLanguage == "en");
        ApplyLanguageCardStyle(langZhBorder, selectedLanguage == "zh");
        ApplyLanguageCardStyle(langKoBorder, selectedLanguage == "ko");
        ApplyLanguageCardStyle(langJaBorder, selectedLanguage == "ja");
        ApplyLanguageCardStyle(langFrBorder, selectedLanguage == "fr");
    }

    // Công dụng: áp dụng style cho từng card ngôn ngữ theo trạng thái chọn/bỏ chọn.
    private void ApplyLanguageCardStyle(Border border, bool isSelected)
    {
        border.BackgroundColor = Color.FromArgb(isSelected ? "#ECFDF5" : "#FFFFFF");
        border.Stroke = new SolidColorBrush(Color.FromArgb(isSelected ? "#0F766E" : "#CBD5E1"));
        border.StrokeThickness = isSelected ? 2 : 1;
    }
}
