# 24 (A1) report — agy gemini-4-hydrogen-medium + lead
## Report: 24-a1-maui-redesign
- **Summary:** Áp dụng giao diện sáng theo `DESIGN.md` cho màn chính MAUI: bản đồ ở trên chiếm 60% chiều cao, dưới là thẻ POI gần nhất (khoảng cách mono) + nút nghe/xem chi tiết là nút phụ; thêm banner TTS khi tự phát trong geofence và sửa lỗi nhãn `LIVE` còn hiện sau khi dừng theo dõi.
- **Files changed:** [Colors.xaml](file:///D:/DoAnTMAT/feature_update/wt-agy-a1-maui/mobile-app/FoodGuideApp/Resources/Styles/Colors.xaml), [Styles.xaml](file:///D:/DoAnTMAT/feature_update/wt-agy-a1-maui/mobile-app/FoodGuideApp/Resources/Styles/Styles.xaml) (bỏ toàn bộ `AppThemeBinding`, thêm `CardBorder` viền 2px `Ink` bo 6), [MainPage.xaml](file:///D:/DoAnTMAT/feature_update/wt-agy-a1-maui/mobile-app/FoodGuideApp/MainPage.xaml), [MainPage.xaml.cs](file:///D:/DoAnTMAT/feature_update/wt-agy-a1-maui/mobile-app/FoodGuideApp/MainPage.xaml.cs).
- **Controls / handlers mới (cho A2 test):** `liveBadge`, `ttsBannerBorder`, `ttsStampLabel` ("ĐANG THUYẾT MINH"), `ttsPoiNameLabel`, `stopTtsButton` ("Dừng", 52dp, `Primary`) -> handler `OnStopTtsClicked` gọi `audioManager.StopCurrent()` và `HideSpeakingBanner()`.
- **Cách biết TTS bắt đầu / kết thúc:** `AudioQueueManager.EnqueueAsync` chỉ đưa job vào `Channel` và không phát event hay trả `Task` chờ `SpeakAsync`, nên app hiện tem ngay lúc gọi `EnqueueAsync` trong `CheckEnterPoi`, ẩn ngay khi bấm `stopTtsButton` / `OnStopTrackingClicked` / `OnDisappearing`, và dùng timer ước lượng theo độ dài chuỗi (`ShowSpeakingBanner`) để tự ẩn khi đọc xong.
- **Commands run + result:** Không chạy lệnh shell theo yêu cầu (lead tự chạy `dotnet build mobile-app/FoodGuideApp -f net9.0-android`).
- **Open issues / questions for lead:** Nếu muốn ẩn tem "ĐANG THUYẾT MINH" chính xác tuyệt đối theo thời điểm `TextToSpeech.Default.SpeakAsync` kết thúc (thay vì timer ước lượng), cần thêm event trong `Services/AudioQueueManager.cs` (ngoài scope task này).

- Lead: thay timer ước lượng bằng event thật `AudioQueueManager.PlaybackStarted/PlaybackEnded` (bắn quanh `TextToSpeech.SpeakAsync`); tem hiện khi TTS bắt đầu, ẩn khi xong/dừng/lỗi.
- Build Android: 0 error, 25 warning (baseline).
