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

                var loaded = await PoiNavigationService.LoadPoiToPreferencesAsync(poiId);
                if (Navigation.ModalStack.LastOrDefault() != this)
                    return;

                if (!loaded)
                {
                    await DisplayAlert("Không mở được địa điểm", "Kiểm tra mã QR và kết nối mạng rồi thử lại.", "OK");
                    return;
                }

                _ = _usageTrackingService.TrackQrScanAsync(poiId);
                var shell = Shell.Current;
                // Điều hướng tab bằng Shell để cùng lúc đóng modal quét mã.
                await shell.GoToAsync("//pois", animate: false);
                await shell.Navigation.PushAsync(new PoiInfoPage());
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
        await Navigation.PopModalAsync();
    }
}
