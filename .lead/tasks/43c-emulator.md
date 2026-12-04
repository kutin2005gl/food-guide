# 43c — Kiểm trên emulator cho task 43 (chỉ test, KHÔNG sửa code)
Môi trường như .lead/tasks/41b-emulator.md (API tạm port 5841, DB tạm trong ../tmp-43, key Azure giả, APK build lại từ HEAD với -p:ApiBaseUrl=http://10.0.2.2:5841). Không cần đo thời gian. KHÔNG đụng API 5200, dashboard 5210, ngrok, DB thật.
1. (QUAN TRỌNG) Online: đăng nhập → tab Bản đồ hiện tile + marker quán, overlay "Đang tải bản đồ…" biến mất. Chuyển tab rồi quay lại vẫn hiện, đổi ngôn ngữ vẫn hiện.
2. (QUAN TRỌNG) Online: mở chi tiết tour → bản đồ + lộ trình hiện.
3. Tab Bản đồ khi không tải được Leaflet: đăng nhập online, force-stop, xoá cache WebView (`run-as <package> rm -rf cache app_webview`), tắt wifi + data, mở app → tab Bản đồ hiện "Không tải được bản đồ" + "Thử lại" → bật mạng → bấm Thử lại → bản đồ và marker hiện.
4. Tile tour: sau khi đã xem tour online một lần (Leaflet có cache), tắt mạng → mở tour → bật mạng → bấm "Thử lại" → tile vẽ lại. Nếu không tạo được tình huống thì ghi KHÔNG KIỂM ĐƯỢC, đừng cố.
5. Hàng đợi sự kiện: tắt mạng → mở chi tiết một quán → `run-as <package> cat <đường dẫn>/pending-tracking-events.json` có sự kiện, không có loại "location" → bật mạng → mở quán khác → file rỗng dần.
Nộp screenshot + 1 video `TONG-HOP.mp4` vào .lead/evidence/43/, report PASS/FAIL ra .lead/reports/43c-emulator.md. Xong tắt emulator + API tạm do mình mở.

## Cách gọi lệnh (bắt buộc, quyền đã cấp sẵn đúng dạng này)
Chỉ dùng tool Bash, một lệnh mỗi lần, gọi đúng đường dẫn đầy đủ: `D:/Android/sdk/platform-tools/adb.exe ...` và `D:/Android/sdk/emulator/emulator.exe ...` (KHÔNG gõ `adb` trống, không PowerShell, không tiền tố env). `dotnet ...` chạy trực tiếp; lệnh chạy lâu (emulator, API) dùng run_in_background.
