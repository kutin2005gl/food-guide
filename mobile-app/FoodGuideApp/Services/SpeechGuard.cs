namespace FoodGuideApp.Services;

// Công dụng: Android TTS có thể trả về "xong" ngay lập tức khi engine lỗi (vd. mã -7,
// chưa cài giọng đọc) mà không ném exception. Hàm này nhận ra trường hợp đó.
public static class SpeechGuard
{
    // Tốc độ đọc nhanh nhất hợp lý (ký tự/giây); nhanh hơn nhiều nghĩa là không có tiếng.
    private const double MaxCharsPerSecond = 30.0;

    public static bool CompletedTooFast(string text, TimeSpan elapsed)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var minimumSeconds = text.Trim().Length / MaxCharsPerSecond;
        return elapsed.TotalSeconds < minimumSeconds * 0.5;
    }
}
