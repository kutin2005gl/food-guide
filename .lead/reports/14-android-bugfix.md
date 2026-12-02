## Report: 14 — sửa bug app Android (report 09)
- Agent: Lead (không dùng worker, thay đổi nhỏ). Nhánh `lead/android-bugfix`.
- Build: `dotnet build ... -f net9.0-android`: 0 error, 25 warning (bằng baseline).

### Đã sửa
| Bug | Nguyên nhân | Cách sửa |
|---|---|---|
| Deep link `foodguide://poi/{id}` crash | `AndroidManifest.xml` khai báo tên activity viết tay, không khớp class sinh ra | Bỏ activity khỏi manifest, dùng `[IntentFilter]` trên `MainActivity`; `OnCreate`/`OnNewIntent` chuyển URI sang `App.DispatchLink` (cold start giữ link tới khi Shell sẵn sàng) |
| Chạm thẻ ngôn ngữ không chọn | Handler kiểm tra `sender is TapGestureRecognizer`, nhưng `sender` là View | Dùng `e.Parameter` |
| Dịch thiếu | Nhiều nhãn cứng tiếng Việt; tên tab chỉ set lúc mở app; dòng "Đã hiển thị N POI" không gán lại khi đổi ngôn ngữ | Thêm `UiText` (6 ngôn ngữ), đặt tên + gán lại nhãn ở Home/POI/POI list/Tour; `AppShell.RefreshTabTitles()` gọi sau khi lưu |
| TTS lỗi vẫn "Đã phát xong" + ghi `poi_listen` | Android TTS có thể trả về ngay khi engine lỗi (mã -7) mà không ném exception | `SpeechGuard.CompletedTooFast` (đọc nhanh hơn 50% tốc độ tối đa 30 ký tự/giây = lỗi), báo lỗi, chỉ ghi event khi phát thật hoặc người dùng bấm Dừng; `AudioQueueManager` không đánh dấu đã phát |

### Test trên emulator (AVD `foodguide_api35`, API tạm 5821 + bản sao DB backup 2026-12-01)
- Deep link cold start (`foodguide://poi/2`) và khi app đang mở (`poi/1`): không crash, mở đúng trang chi tiết; ngôn ngữ English giữ sau cài lại.
- Chạm vào thẻ English (không chạm radio): chọn được, Lưu → toàn bộ tab bar, Cài đặt, POI, Tour, Home, chi tiết POI chuyển sang English.
- TTS: bấm Replay, hiện "Playing audio..." rồi "Finished playing", ghi 1 event `poi_listen` (phát thật).

### Chưa test được
- Luồng TTS lỗi (-7): lần này engine Google TTS chạy bình thường nên không tái hiện; chỉ xác minh bằng đọc code, chưa có unit test (project MAUI chưa có test project).
- Tiếng thật (emulator `-no-audio`), nội dung zh/ko/ja/fr (chỉ thử English), QR thật, tile bản đồ, thiết bị thật.
- Emulator vẫn hay "isn't responding" khi chạm (main thread rảnh, giống report 09); khởi động lại app thì hết.
- Bug 5, 6, 7 của report 09 không nằm trong task này (bug 5 đã xử lý ở task 13).
