## Report: 52b — build và kiểm tra task 52 trên emulator

Worker: Claude Code `claude-sonnet-5-5`. Ngày 2026-12-06. Không commit, không push.

### Kết quả tổng
Build 0 error, 11 warning (bằng develop). Cả 4 kịch bản a–d PASS sau khi sửa **2 lỗi** trong file task 52 (chi tiết bên dưới). Có 1 lỗi nặng nếu không sửa: bấm "OpenStreetMap" không mở trình duyệt.

### Build
Lệnh: `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android -p:ApiBaseUrl=http://10.0.2.2:5852` (cần `global.json` tạm ghim SDK 9.0.319 + `-p:AndroidSdkDirectory=D:/Android/sdk/ -p:JavaSdkDirectory=D:/Android/jdk`; `global.json` đã xoá).

| | Error | Warning |
|---|---|---|
| `foodguide/develop` (worktree tạm `tmp-52-base`, đã xoá) | 0 | 11 |
| task 52 (trước khi tôi sửa) | 0 | 11 |
| task 52 (sau khi sửa, build đầy đủ lần 3) | 0 | 11 |

11 warning là các `MA002` + `CA1416`/`CA1422` ở `Platforms/Android/Services/*` (không thuộc task 52), danh sách giống develop. Build lần 4 (chỉ đổi manifest) chỉ hiện 1 warning vì build tăng dần, không phải regress.
Log: `D:/DoAnTMAT/evidence/52/52b-build-task*.log`, `52b-build-develop.log`.

### Emulator
AVD `foodguide_api35` (`-read-only -no-window -no-snapshot`), màn 1080×2340. API tạm từ worktree này, cổng **5852**, DB là bản copy của `tmp-48/FoodGuide.db`, `AzureTts__Key=dummy`. APK build với `ApiBaseUrl=http://10.0.2.2:5852`. Không đụng 5200/5210, ngrok, DB thật.

Vị trí giả: `adb emu geo fix 106.7040 10.7605` (Vĩnh Khánh). **Lưu ý môi trường:** emulator chỉ chuyển toạ độ cho app khi lệnh `geo fix` được gửi lúc app đang xin GPS, nên tôi chạy vòng lặp `geo fix` mỗi 2 giây ở nền trong lúc quay (đã dừng).

Video: `D:/DoAnTMAT/evidence/52/TONG-HOP.mp4` (540×1170, 20 phút 26 giây, ghép 7 đoạn bằng ffmpeg; đoạn gốc ở `evidence/52/seg/seg[A-G].mp4`). Mốc thời gian dưới đây lấy từ ảnh mẫu mỗi 20 giây, sai lệch khoảng ±20 giây.

| # | Kịch bản | Kết quả | Mốc video |
|---|---|---|---|
| a | `pm clear` → mở app → màn giải thích → "Cho phép vị trí" → hộp thoại hệ thống "While using the app" → tự có vị trí (Lat 10.760500, Lng 106.703998), không có công tắc GPS | PASS | 0:40 giải thích · 1:20 vị trí hiện |
| a+ | Đã cấp quyền → mở lại app: có vị trí ngay, không hỏi lại (thấy lại ở đầu đoạn b) | PASS | ~4:00 |
| b1 | Bản đồ chính: bấm "OpenStreetMap" → Chrome mở `openstreetmap.org/copyright`; Back → app vẫn ở bản đồ. Không có link "Leaflet" | PASS (sau khi sửa lỗi 2) | 4:40–5:40 |
| b2 | Bản đồ tour: "© OpenStreetMap contributors, OSRM", không có Leaflet; bấm → Chrome; Back → vẫn ở trang tour | PASS (lần bấm đầu có lúc không phản hồi, xem "Lưu ý") | 7:00–7:40 |
| b3 | Bản đồ POI (cuộn xuống "Vị trí và bán kính"): bấm → Chrome, Back → vẫn ở trang POI | PASS | 9:40–10:20 |
| c | Tab Tour → "Bắt đầu tour" → xin quyền thông báo → GPS bật (icon trên status bar), tab Bản đồ hiện LIVE + "Ốc Đào II 35 m"; "Kết thúc tour" → GPS tắt (log `gps provider -registration` 16:05:15) | PASS | 12:00–13:40 |
| d | `pm clear` → "Cho phép" → "Don't allow" → hiện ô "Chọn tỉnh/thành" + "Thử lại vị trí" → bộ chọn 34 tỉnh → chọn Hà Nội → bản đồ canh giữa Hà Nội | PASS | 14:20 giải thích · 15:20 ô chọn tỉnh · 16:00 Hà Nội |
| d+ | Cài đặt có "Dùng vị trí của tôi" (mặc định bật). Tắt → nút "Thử lại vị trí" biến mất, vẫn dùng Hà Nội | PASS | 16:20 |
| d++ | Cấp quyền bằng `pm grant`, bật lại, bắt đầu tour (GPS chạy), vào Cài đặt tắt công tắc → GPS dừng ngay (`gps/network provider -registration` 16:11:22), trang tour ghi "Vị trí đang tắt trong Cài đặt." | PASS | 17:30–20:00 |

### Lỗi đã sửa (chỉ trong `mobile-app/FoodGuideApp/**`)
1. **`Platforms/Android/AndroidManifest.xml` — thiếu `<queries>`.** Trên Android 11+ `Browser.OpenAsync` ném `FeatureNotSupportedException` ("Specified method is not supported", log `[MAP LINK]`) vì app không thấy trình duyệt nào, nên bấm link không làm gì (tệ hơn: bị `catch` nuốt). Thêm `<queries>` cho intent `VIEW` với scheme `http`/`https`. Sau đó Chrome mở đúng.
2. **`Services/LocationProvider.cs` — vị trí cũ và timeout quá ngắn.**
   - Trước: dùng "last known" bất kể tuổi. Trên emulator trả toạ độ California từ lúc boot; trên máy thật có thể là vị trí cũ hàng giờ.
   - Sau: nếu last known cũ hơn 2 phút (hoặc không có) thì xin 1 lần `GeolocationAccuracy.Low`; nếu lần xin này lỗi/quá hạn thì dùng lại last known cũ.
   - Timeout 1 lần xin tăng từ 4 giây lên **12 giây**, vì HAL GPS emulator cần khoảng 7 giây để có fix đầu (đo được) — với 4 giây thì không bao giờ kịp.
   - Số 2 phút và 12 giây là lựa chọn của tôi; lead có thể chỉnh.

### Lưu ý và vấn đề còn mở
- **Bấm link lần đầu trên bản đồ tour:** một lần (tại 6:30) cú chạm đầu chỉ gạch chân link mà không mở trình duyệt, cú chạm thứ hai mở được. Bản đồ chính và POI thì mở ngay lần đầu. Chưa tái hiện lại, nghi do WebView chưa nhận focus lần chạm đầu. Không chặn merge.
- **Trình duyệt trên emulator báo "This site can't be reached" (DNS_PROBE_FINISHED_NXDOMAIN)** cho `www.openstreetmap.org` — do DNS của emulator (tile từ `tile.openstreetmap.de` vẫn tải được). URL mở ra đúng. Máy thật nên kiểm lại một lần.
- Chrome lần đầu chạy hiện màn chào + hộp thoại thông báo; đã bấm "Use without an account" và "No thanks" trong video.
- Nút **"Cancel"** của bộ chọn tỉnh là tiếng Anh (hộp thoại mặc định của MAUI Picker, chưa Việt hoá/6 ngôn ngữ). Danh sách tỉnh thì tiếng Việt. Đề xuất sửa ở task sau.
- ANR một lần ở lần mở đầu tiên ngay sau `install -r` (tôi mở app khi `cmd package compile` vừa xong); mở lại thì ổn. Giống ghi nhận ở báo cáo 48, nhiều khả năng do emulator quá tải, chưa chứng minh.
- Sau khi từ chối quyền, công tắc "Dùng vị trí của tôi" vẫn bật (đúng thiết kế: đây là tuỳ chọn người dùng, không phải trạng thái quyền). Kiểm tra trên máy thật: luồng "từ chối hẳn" (Don't ask again) → nút "Thử lại vị trí" mở cài đặt hệ thống, tôi chưa chạy riêng.
- Chưa test Windows/iOS. Chưa chạy `dotnet test`.

### Dọn dẹp
Đã tắt: API tạm 5852, emulator, adb server, vòng lặp `geo fix`. Đã xoá: `tmp-52` (DB tạm, API publish, log), worktree `tmp-52-base`, `global.json` tạm. Không commit/push.
Thay đổi mới của tôi (chưa commit) nằm trong `Services/LocationProvider.cs` và `Platforms/Android/AndroidManifest.xml`; các file khác là của Codex.

### Bằng chứng
`D:/DoAnTMAT/evidence/52/`: `TONG-HOP.mp4`, `seg/seg[A-G].mp4`, `52b-build-*.log`.
