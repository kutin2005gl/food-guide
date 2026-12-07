using System.Globalization;
using FoodGuideApp.Services;

namespace FoodGuideApp;

public partial class SettingsPage : ContentPage
{
    private static readonly string[] supportedLanguages = ["vi", "en", "zh", "ja", "ko", "fr"];
    private string selectedLanguage = "vi";
    private bool updatingControls;

    public SettingsPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadSettings();
        ApplyLanguageToUI();
    }

    private void LoadSettings()
    {
        updatingControls = true;
        useLocationSwitch.IsToggled = LocationProvider.IsEnabled;
        selectedLanguage = LanguageManager.CurrentLanguage;
        var settings = GeofenceSettings.Load();
        var savedRadius = GeofenceSettings.LoadSavedRadius();
        radiusEntry.Text = savedRadius.ToString("0.##", CultureInfo.CurrentCulture);
        radiusSlider.Value = savedRadius;
        perPoiRadiusButton.IsChecked = !settings.CustomRadius.HasValue;
        customRadiusButton.IsChecked = settings.CustomRadius.HasValue;
        updatingControls = false;
        UpdateLanguageChips();
        UpdateRadiusMode();
    }

    private void ApplyLanguageToUI()
    {
        useLocationLabel.Text = LocalizationHelper.UseMyLocation;
        SemanticProperties.SetDescription(useLocationSwitch, useLocationLabel.Text);
        Title = titleLabel.Text = LanguageManager.Get("Cài đặt", "Settings", "设置", "설정", "設定", "Paramètres");
        subTitleLabel.Text = LanguageManager.Get(
            "Tùy chỉnh ngôn ngữ và bán kính kích hoạt thuyết minh cho ứng dụng.", "Choose the language and narration radius.",
            "选择语言及讲解触发半径。", "언어와 안내 반경을 선택하세요.", "言語と解説の起動半径を設定します。",
            "Choisissez la langue et le rayon de déclenchement.");
        languageTitleLabel.Text = LanguageManager.Get("NGÔN NGỮ THUYẾT MINH", "NARRATION LANGUAGE", "讲解语言",
            "안내 언어", "解説言語", "LANGUE DU COMMENTAIRE");
        languageDescLabel.Text = LanguageManager.Get("Chọn ngôn ngữ hiển thị và thuyết minh", "Choose display and narration language",
            "选择界面及讲解语言", "화면 및 안내 언어를 선택하세요", "表示と解説の言語を選択", "Choisissez la langue de l’interface et du commentaire");
        radiusTitleLabel.Text = LanguageManager.Get("BÁN KÍNH KÍCH HOẠT", "ACTIVATION RADIUS", "触发半径",
            "안내 반경", "起動半径", "RAYON DE DÉCLENCHEMENT");
        radiusHintLabel.Text = LanguageManager.Get("Khoảng cách để bắt đầu thuyết minh khi đến gần quán",
            "Distance at which narration starts near a place", "靠近餐馆时触发讲解的距离",
            "식당에 접근할 때 안내가 시작되는 거리", "飲食店に近づいたときに解説が始まる距離",
            "Distance de déclenchement à proximité d’un restaurant");
        perPoiRadiusButton.Content = LanguageManager.Get("Theo từng quán", "By place", "按餐馆", "식당별",
            "飲食店ごと", "Par restaurant");
        perPoiHintLabel.Text = LanguageManager.Get("Mỗi quán dùng bán kính riêng", "Use each place’s radius",
            "各餐馆使用各自的半径", "식당마다 설정된 반경을 사용합니다", "飲食店ごとの半径を使用", "Utiliser le rayon de chaque restaurant");
        customRadiusButton.Content = LanguageManager.Get("Tuỳ chỉnh", "Custom", "自定义", "사용자 지정", "カスタム", "Personnalisé");
        customHintLabel.Text = LanguageManager.Get("Một bán kính chung cho mọi quán", "Use one radius for all places",
            "所有餐馆共用一个半径", "모든 식당에 동일한 반경을 사용합니다", "すべての飲食店に共通の半径を使用",
            "Utiliser un rayon commun à tous les restaurants");
        sharedRadiusLabel.Text = LanguageManager.Get("Bán kính chung", "Shared radius", "共用半径", "공통 반경",
            "共通の半径", "Rayon commun");
        radiusEditorHint.Text = LanguageManager.Get("Chọn «Tuỳ chỉnh» để nhập hoặc kéo trong khoảng 10–200 m.",
            "Select Custom to enter or slide between 10 and 200 m.", "选择自定义后可在 10 至 200 米之间设置。",
            "사용자 지정을 선택해 10~200m 범위에서 설정하세요.", "カスタムを選択して10〜200mの間で設定してください。",
            "Sélectionnez Personnalisé pour régler le rayon entre 10 et 200 m.");
        aboutTitleLabel.Text = LanguageManager.Get("THÔNG TIN", "ABOUT", "关于", "정보", "情報", "À PROPOS");
        versionTitleLabel.Text = LanguageManager.Get("Phiên bản", "Version", "版本", "버전", "バージョン", "Version");
        versionLabel.Text = AppInfo.Current.VersionString;
        saveButton.Text = LanguageManager.Get("Lưu cài đặt", "Save settings", "保存设置", "설정 저장", "設定を保存", "Enregistrer");
        statusLabel.Text = LanguageManager.Get("Chưa có thay đổi", "No changes yet", "尚未更改",
            "변경 사항 없음", "変更なし", "Aucun changement");
    }

    private void OnUseLocationToggled(object sender, ToggledEventArgs e)
    {
        if (!updatingControls)
            LocationProvider.IsEnabled = e.Value;
    }

    private void UpdateLanguageChips()
    {
        var resources = Application.Current!.Resources;
        languageOptions.Children.Clear();
        foreach (var language in supportedLanguages)
        {
            var selected = language == selectedLanguage;
            var chip = new Button
            {
                Text = LanguageManager.GetLanguageName(language),
                Style = (Style)resources["SecondaryButton"],
                BackgroundColor = (Color)resources[selected ? "Ink" : "Surface"],
                TextColor = (Color)resources[selected ? "Surface" : "Ink"],
                Padding = new Thickness(12, 6),
                Margin = new Thickness(0, 0, 8, 6)
            };
            chip.Clicked += (_, _) =>
            {
                selectedLanguage = language;
                UpdateLanguageChips();
            };
            languageOptions.Children.Add(chip);
        }
    }

    private void OnRadiusModeChanged(object sender, CheckedChangedEventArgs e)
    {
        if (!updatingControls && e.Value)
            UpdateRadiusMode();
    }

    private void UpdateRadiusMode()
    {
        var resources = Application.Current!.Resources;
        var custom = customRadiusButton.IsChecked;
        perPoiCard.BackgroundColor = (Color)resources[custom ? "Surface" : "SelectedSurface"];
        customCard.BackgroundColor = (Color)resources[custom ? "SelectedSurface" : "Surface"];
        radiusEditor.IsEnabled = custom;
        radiusEditor.Opacity = custom ? 1 : 0.65;
    }

    private void OnRadiusTextChanged(object sender, TextChangedEventArgs e)
    {
        if (updatingControls || !TryReadRadius(e.NewTextValue, out var radius))
            return;

        updatingControls = true;
        radiusSlider.Value = radius;
        updatingControls = false;
    }

    private void OnRadiusSliderChanged(object sender, ValueChangedEventArgs e)
    {
        if (updatingControls || radiusEntry is null)
            return;

        updatingControls = true;
        radiusEntry.Text = Math.Round(e.NewValue).ToString(CultureInfo.CurrentCulture);
        updatingControls = false;
    }

    private static bool TryReadRadius(string? text, out double radius) =>
        (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out radius) ||
         double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out radius)) &&
        GeofenceSettings.IsValidRadius(radius);

    private async void OnSaveSettingsClicked(object sender, EventArgs e)
    {
        double? radius = null;
        if (customRadiusButton.IsChecked)
        {
            if (!TryReadRadius(radiusEntry.Text, out var parsed))
            {
                await DisplayAlert(sharedRadiusLabel.Text, radiusEditorHint.Text, "OK");
                radiusEntry.Focus();
                return;
            }
            radius = parsed;
        }

        Preferences.Set("app_language", selectedLanguage);
        GeofenceSettings.Save(radius);
        ApplyLanguageToUI();
        (Shell.Current as AppShell)?.RefreshTabTitles();
        statusLabel.Text = radius is double saved
            ? LanguageManager.Get($"Đã lưu bán kính {saved:0.##} m", $"Saved radius of {saved:0.##} m",
                $"已保存半径 {saved:0.##} 米", $"반경 {saved:0.##}m 저장됨", $"半径 {saved:0.##}m を保存",
                $"Rayon de {saved:0.##} m enregistré")
            : LanguageManager.Get("Đã lưu bán kính theo từng quán", "Saved each place’s radius",
                "已保存按餐馆设置", "식당별 반경으로 저장됨", "飲食店ごとの半径を保存", "Rayon par restaurant enregistré");
    }
}
