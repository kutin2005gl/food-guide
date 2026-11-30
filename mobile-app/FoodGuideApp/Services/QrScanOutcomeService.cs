using System.Diagnostics;

namespace FoodGuideApp.Services;

public class QrScanOutcomeService
{
    public QrScanOutcome Generate()
    {
        // Code mới: random kết quả sau khi quét QR thành công để không chạm vào logic QR cũ.
        var randomValue = Random.Shared.Next(0, 2);
        var result = randomValue == 0 ? "Mạnh" : "Yếu";

        Debug.WriteLine($"[QR_SCAN_OUTCOME] random={randomValue}, result={result}");

        return new QrScanOutcome(randomValue, result);
    }
}

public sealed record QrScanOutcome(int RandomValue, string Result);
