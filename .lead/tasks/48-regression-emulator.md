# 48 — Kiểm thử hồi quy toàn bộ app trước khi merge main (chỉ test, KHÔNG sửa code)

Mục tiêu: chạy hết kịch bản người dùng trên app Android với code `develop` mới nhất (đã gồm fix bảo mật API: rate limit, kiểm tra ảnh upload, giới hạn TTS). Ghi PASS/FAIL từng mục, không sửa code.

## Môi trường
- AVD `foodguide_api35`, emulator `-read-only -no-window -no-snapshot -memory 2048`. SDK 9.0.319 (global.json tạm đã có, KHÔNG commit).
- API tạm: lead đã publish sẵn vào `../tmp-48/api/app`; chạy từ đó ở cổng **5848**, DB tạm `../tmp-48/FoodGuide.db` (tự tạo + seed), truyền `AzureTts:Key=dummy`, `Jwt:Key` giả ≥ 32 ký tự, `SeedAdmin:Username=e2e-admin`, `SeedAdmin:Password` tự đặt. KHÔNG đụng API 5200, dashboard 5210, ngrok, DB thật. Chỉ tắt process do mình mở.
- APK: `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android --no-restore -p:AndroidSdkDirectory=D:/Android/sdk -p:ApiBaseUrl=http://10.0.2.2:5848` (lead đã restore sẵn).

## Kịch bản (theo thứ tự, quay chung 1 video)
1. Mở app lần đầu (sau `pm clear`), vào app / đăng nhập nếu có → tab Bản đồ: tile + marker quán hiện, overlay tải biến mất.
2. Tab Quán ăn: danh sách hiện **kèm ảnh quán** (ảnh đi qua middleware mới `/images/pois`). Mở chi tiết 1 quán: tên, mô tả, ảnh, nút nghe thuyết minh. Bấm nghe: có âm thanh hoặc thông báo hợp lý (Azure key giả → app phải fallback/báo lỗi rõ, KHÔNG crash).
3. Tab Tour: danh sách → chi tiết tour: bản đồ + lộ trình + danh sách điểm dừng; mô tả ghi "khoảng 740 m" nếu DB tạm seed như vậy (nếu seed khác thì chỉ ghi lại, không FAIL).
4. Cài đặt: đổi ngôn ngữ (vd. English) → nội dung/menu đổi theo; đổi lại Tiếng Việt.
5. GPS: `emu geo fix` tới toạ độ một quán (xem DB tạm/Swagger `GET /api/poi`) → app nhận vị trí, gợi ý/phát thuyết minh quán gần. Ghi thời gian từ lúc bật tới khi có vị trí đầu tiên (ước lượng là đủ).
6. Deep link: `adb shell am start -a android.intent.action.VIEW -d foodguide://poi/<id>` → mở đúng chi tiết quán. Thử thêm `foodguide://poi/abc` → không crash.
7. Offline: tắt wifi + data → mở nguội app → danh sách quán + tour hiện từ cache, tour ghi lộ trình ước lượng; bật mạng → bấm "Thử lại" ở tour → tile hiện.
8. Analytics sau rate limit: sau các bước trên, gọi `curl -s http://localhost:5848/api/...` (login admin lấy token rồi xem endpoint thống kê/usage trong Swagger) → có sự kiện từ app ghi nhận; app không bị lỗi 429 trong logcat (`adb logcat -d | grep -i " 429"`).
9. Crash check: `adb logcat -d -b crash` rỗng.

## Nộp
- Screenshot từng mục + ĐÚNG 1 video `TONG-HOP.mp4` (ghép nhiều đoạn `screenrecord` nếu cần) vào `D:/DoAnTMAT/evidence/48/`.
- Report `.lead/reports/48-regression-emulator.md`: bảng mục · PASS/FAIL/KHÔNG KIỂM ĐƯỢC · ghi chú; lỗi kèm bước tái hiện.
- Xong tắt emulator + API tạm do mình mở.

## Cách gọi lệnh (bắt buộc)
Chỉ dùng tool Bash, một lệnh mỗi lần, đường dẫn đầy đủ: `D:/Android/sdk/platform-tools/adb.exe ...`, `D:/Android/sdk/emulator/emulator.exe ...` (không gõ `adb` trống, không PowerShell, không tiền tố env). `dotnet ...` chạy trực tiếp; lệnh chạy lâu (emulator, API) dùng run_in_background.
