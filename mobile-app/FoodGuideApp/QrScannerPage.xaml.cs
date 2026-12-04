using FoodGuideApp.Services;
using Microsoft.Maui.Controls;

namespace FoodGuideApp;

public partial class QrScannerPage : ContentPage
{
    private bool isProcessing = false;
    private readonly UsageTrackingService _usageTrackingService = new();

    public QrScannerPage()
    {
        InitializeComponent();
        scannerTitle.Text = Title = LanguageManager.Get("Quét mã QR", "Scan QR code", "扫描二维码", "QR 코드 스캔", "QRコードをスキャン", "Scanner le code QR");
        scanningLabel.Text = LanguageManager.Get("ĐANG QUÉT", "SCANNING", "正在扫描", "스캔 중", "スキャン中", "LECTURE EN COURS");
        scanHintLabel.Text = LanguageManager.Get("Đưa mã QR vào giữa khung để quét", "Center the QR code in the frame",
            "将二维码对准取景框", "QR 코드를 프레임 중앙에 맞추세요", "QRコードを枠の中央に合わせてください",
            "Placez le code QR au centre du cadre");
        scanHelpLabel.Text = LanguageManager.Get("Mã QR tại mỗi quán mở trang chi tiết của quán.",
            "Each restaurant’s QR code opens its details.", "扫描餐馆二维码可打开详情。",
            "식당의 QR 코드를 스캔하면 상세 정보가 열립니다.", "飲食店のQRコードで詳細を表示します。",
            "Le code QR d’un restaurant ouvre sa fiche.");
        closeButton.Text = LanguageManager.Get("Đóng", "Close", "关闭", "닫기", "閉じる", "Fermer");
        UpdateTorchButton();
    }

    private void BarcodeReader_BarcodesDetected(object sender, ZXing.Net.Maui.BarcodeDetectionEventArgs e)
    {
        var result = e.Results?.FirstOrDefault();
        if (result == null)
            return;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (isProcessing || Navigation.ModalStack.LastOrDefault() != this)
                return;

            isProcessing = true;
            barcodeReader.IsDetecting = false;
            try
            {
                string rawValue = result.Value?.Trim() ?? string.Empty;

                if (!TryParsePoiId(rawValue, out int poiId) || poiId <= 0)
                {
                    await DisplayAlert("Mã QR không hợp lệ", "Hãy quét mã QR của một địa điểm FoodGuide.", "OK");
                    return;
                }

                var poi = await PoiNavigationService.LoadPoiAsync(poiId);
                if (Navigation.ModalStack.LastOrDefault() != this)
                    return;

                if (poi is null)
                {
                    await DisplayAlert("Không mở được địa điểm", "Kiểm tra mã QR và kết nối mạng rồi thử lại.", "OK");
                    return;
                }

                _ = _usageTrackingService.TrackQrScanAsync(poiId);
                var shell = Shell.Current;
                // Điều hướng tab bằng Shell để cùng lúc đóng modal quét mã.
                await shell.GoToAsync("//pois", animate: false);
                Preferences.Set("highlight_poi_id", poi.Id);
                await shell.Navigation.PushAsync(new PoiInfoPage(poi));
            }
            catch (HttpRequestException)
            {
                if (Navigation.ModalStack.LastOrDefault() == this)
                    await DisplayAlert("Lỗi kết nối", "Không tải được địa điểm. Hãy kiểm tra kết nối và thử lại.", "OK");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[QR ERROR] {ex}");
                var page = Navigation.ModalStack.LastOrDefault() ?? Shell.Current.CurrentPage;
                await page.DisplayAlert("Lỗi", "Không mở được địa điểm từ mã QR.", "OK");
            }
            finally
            {
                isProcessing = false;
                if (Navigation.ModalStack.LastOrDefault() == this)
                    barcodeReader.IsDetecting = true;
            }
        });
    }

    private bool TryParsePoiId(string rawValue, out int poiId)
    {
        poiId = 0;

        if (int.TryParse(rawValue, out poiId))
            return true;

        if (rawValue.StartsWith("POI:", StringComparison.OrdinalIgnoreCase))
        {
            string idPart = rawValue.Substring(4).Trim();
            return int.TryParse(idPart, out poiId);
        }

        if (Uri.TryCreate(rawValue, UriKind.Absolute, out var absoluteUri))
        {
            if (absoluteUri.Scheme.Equals("foodguide", StringComparison.OrdinalIgnoreCase) &&
                absoluteUri.Host.Equals("poi", StringComparison.OrdinalIgnoreCase))
                return int.TryParse(absoluteUri.AbsolutePath.Trim('/'), out poiId);

            return TryParsePoiIdFromPath(absoluteUri.AbsolutePath, out poiId);
        }

        return TryParsePoiIdFromPath(rawValue, out poiId);
    }

    private static bool TryParsePoiIdFromPath(string path, out int poiId)
    {
        poiId = 0;
        var cleanedPath = path.Trim();
        // Tách các đoạn trong đường dẫn (ví dụ: /p/1 thành ["p", "1"])
        var segments = cleanedPath.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        // Kiểm tra nếu có 2 đoạn và đoạn đầu là "p" hoặc "poi"
        if (segments.Length == 2 &&
           (segments[0].Equals("p", StringComparison.OrdinalIgnoreCase) ||
            segments[0].Equals("poi", StringComparison.OrdinalIgnoreCase)))
        {
            return int.TryParse(segments[1], out poiId);
        }

        return false;
    }

    private async void OnCloseClicked(object sender, EventArgs e)
    {
        if (Navigation.ModalStack.LastOrDefault() == this)
            await Navigation.PopModalAsync();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        barcodeReader.IsDetecting = !isProcessing;
        UpdateTorchButton();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        barcodeReader.IsTorchOn = false;
        barcodeReader.IsDetecting = false;
    }

    private void OnTorchClicked(object sender, EventArgs e)
    {
        barcodeReader.IsTorchOn = !barcodeReader.IsTorchOn;
        UpdateTorchButton();
    }

    private void UpdateTorchButton()
    {
        torchButton.Text = barcodeReader.IsTorchOn
            ? LanguageManager.Get("Tắt đèn pin", "Turn off torch", "关闭手电筒", "손전등 끄기", "ライトを消す", "Éteindre la lampe")
            : LanguageManager.Get("Đèn pin", "Torch", "手电筒", "손전등", "ライト", "Lampe");
    }
}
