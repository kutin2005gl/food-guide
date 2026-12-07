## Report: 53b — build và kiểm tra task 53 (tour gần bạn) trên emulator

Worker: Claude Code `claude-sonnet-5-5`. Ngày 2026-12-06. Không commit, không push. **Không sửa dòng code nào** (không tìm thấy lỗi trong file task 53).

### Kết quả tổng
Build Android 0 error, 11 warning (bằng baseline develop). Cả 4 kịch bản a–d PASS. Không cần chạy lại `dotnet test` vì không đổi code API.

### Build
Lệnh: `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android -p:AndroidSdkDirectory=D:/Android/sdk/ -p:JavaSdkDirectory=D:/Android/jdk -p:ApiBaseUrl=http://10.0.2.2:5853` với `global.json` tạm ghim SDK 9.0.319 (đã xoá).

| | Error | Warning |
|---|---|---|
| task 53 | 0 | 11 (`MA002`, `CA1416`, `CA1422` ở `Platforms/Android/Services/*`, không thuộc task 53) |

Log: `D:/DoAnTMAT/evidence/53/53b-build.log`.

**Lưu ý build (quan trọng cho lần sau):** `dotnet build` thường không tạo APK mới. APK trong `bin/` là bản cũ (log app báo `Failed to connect to /10.0.2.2:5821`, cổng của task cũ). Phải xoá `bin/Debug/net9.0-android/*.apk` rồi chạy thêm `-t:SignAndroidPackage -p:EmbedAssembliesIntoApk=true` (APK 122 MB, log `53b-build-sign.log`), và `adb uninstall` trước khi cài để không còn assembly "fast deployment" cũ.

### Môi trường kiểm tra
- API tạm từ worktree này, cổng **5853**, DB là bản copy của `tmp-48/FoodGuide.db` (đã xoá), `AzureTts__Key=dummy`.
- Thêm vào DB tạm (chỉ DB tạm, không qua API): 3 tour + 5 POI. Tổng 4 tour hoạt động. Khoảng cách tính từ Vĩnh Khánh (10.7605, 106.7040):
  - Food Tour Vĩnh Khánh: 35 m (`near`)
  - Ăn vặt chợ Bến Thành: 1,5 km (`near`)
  - Hải sản Vũng Tàu (Bãi Sau 10.346, 107.084): 61,7 km (`region`)
  - Phố cổ Hà Nội: 1144,3 km (`far`)
- Emulator `foodguide_api35`, màn 1080×2340, quay 540×1170. Vị trí giả bằng vòng lặp `adb emu geo fix 106.7040 10.7605` mỗi 2 giây. Không đụng 5200/5210, ngrok, DB thật.
- Emulator lần đầu chạy ở `-gpu swiftshader_indirect` và 2,5 GB RAM bị ANR hệ thống liên tục (system_server, systemui). Chạy lại với cấu hình mặc định + `-memory 4096 -cores 4` thì ổn định.

### Video
`D:/DoAnTMAT/evidence/53/TONG-HOP.mp4` (540×1170, 5 phút 40 giây, ghép 5 đoạn ở `evidence/53/seg/seg[A-E].mp4`; đoạn A đã cắt bỏ phần đầu và phần chọn English chưa lưu). Mốc dưới đây tính gần đúng (±10 giây).

| # | Kịch bản | Kết quả | Mốc video |
|---|---|---|---|
| a | Cấp quyền vị trí, vị trí giả ở Vĩnh Khánh → tab Tour hiện "Gần bạn" (35 m, 1,5 km) / "Tỉnh lân cận" (61,7 km) / "Nơi khác" (1144,3 km), gần nhất lên đầu | PASS | 1:45–2:13 |
| b | Đổi sang English (Settings → English → "Save settings") → "Near you" / "Nearby provinces" / "Elsewhere", khoảng cách dạng `1.5 km`, tên tour dịch | PASS | 2:14–2:56 |
| c | Settings tắt "Use my location" → tab Map chọn Hà Nội → tab Tour: "Near you" chỉ còn Hanoi Old Quarter (491 m), 3 tour còn lại vào "Elsewhere" (~1144 km) | PASS | 2:56–4:05 |
| d | Tắt API tạm (curl trả 000) → mở lại tab Tour: danh sách từ cache, thứ tự mặc định, không nhóm, không khoảng cách, không crash. Thử thêm cold start (force-stop + mở lại) khi API vẫn tắt: cùng kết quả | PASS | 4:05–4:31 (mở lại tab) · 4:31–5:40 (cold start) |

Log `[TOUR API] Connection failure` ở cả hai lần, không có `FATAL EXCEPTION`.

### Lỗi đã sửa
Không có.

### Vấn đề còn mở / lưu ý
1. **Chọn ngôn ngữ ở Settings chỉ có hiệu lực sau khi bấm "Lưu cài đặt".** Chạm chip English thì chip đổi màu nhưng toàn app vẫn tiếng Việt; chuyển tab mà chưa lưu thì lựa chọn bị bỏ. Đây là thiết kế cũ của Settings, không thuộc task 53, nhưng người dùng dễ tưởng app lỗi.
2. **Lần đầu mở Tour tab chậm (~8 giây)** vì `TourPage` chờ `LocationProvider.GetApproximateLocationAsync()` (đọc GPS, timeout 12 giây) rồi mới gọi API. Danh sách cache (nếu có) hiện trước nên chỉ ảnh hưởng lần đầu. Có thể cân nhắc gọi API song song với việc lấy vị trí hoặc thu timeout riêng cho Tour.
3. **Cache hiện trước rồi mới đổi sang dạng nhóm:** khi có vị trí, người dùng thấy danh sách phẳng (từ cache) trước, vài giây sau mới đổi sang 3 nhóm. Không lỗi, chỉ là nhấp nháy bố cục.
4. **ANR một lần của FoodGuideApp khi cold start** (`Input dispatching timed out ... FocusEvent`, log có `Skipped 175 frames`) trong lúc tôi bấm tab Tour khi bản đồ Leaflet (WebView) đang vẽ. Lần cold start thứ hai đợi bản đồ xong thì không ANR. Nguồn là WebView bản đồ trên emulator chậm (đã thấy ở báo cáo 48 và 52b), không phải trang Tour. Chưa thử trên máy thật.
5. Số lớn không có dấu phân cách hàng nghìn (`1144,3 km`); chấp nhận được nhưng có thể đổi sang `1.144 km` nếu muốn.
6. Nút "Cancel" của bộ chọn tỉnh vẫn là tiếng Anh (đã ghi ở 52b).
7. Chưa kiểm tra Windows/iOS.

### Dọn dẹp
Đã tắt: API tạm 5853, emulator, adb server, vòng lặp `geo fix`. Đã xoá: `tmp-53` (DB tạm), `global.json` tạm, script/pid tạm. Còn 3 tiến trình `dotnet.exe` nhỏ (~2–4 MB, nhiều khả năng là build server/MSBuild node do lệnh build tạo ra); tôi không chắc chúng do tôi khởi động nên để nguyên. `git status` trong worktree chỉ còn các file của task 53 (do Codex) và các file `.lead/`.

### Bằng chứng
`D:/DoAnTMAT/evidence/53/`: `TONG-HOP.mp4`, `seg/seg[A-E].mp4`, `shot_*.png`, `53b-build*.log`, `api-5853.log`, `emulator*.log`.
