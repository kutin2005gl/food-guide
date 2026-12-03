# 41d — Kiểm nhanh bản đồ tour (chỉ test, không sửa code)
Môi trường như .lead/tasks/41b-emulator.md (API tạm 5841, DB tạm, key Azure giả, build lại APK từ HEAD). Không cần đo thời gian.
1. Online: mở chi tiết tour → bản đồ + lộ trình hiện (không kẹt, không báo lỗi sai). Thoát ra vào lại cũng hiện. (QUAN TRỌNG)
2. `pm clear` → mở app online (chưa mở chi tiết tour) → airplane → mở chi tiết tour → phải hiện "Không tải được bản đồ" + Thử lại (tối đa ~10 s) → bật mạng → Thử lại → bản đồ hiện.
3. Không cache + offline: tab Quán ăn tiêu đề "Không tải được danh sách quán".
Nộp screenshot + 1 video `TONG-HOP-v2.mp4` vào .lead/evidence/41/, report PASS/FAIL ra .lead/reports/41d-emulator.md. Xong tắt emulator + API tạm do mình mở.

## Cách gọi lệnh (bắt buộc, quyền đã cấp sẵn đúng dạng này)
Chỉ dùng tool Bash, một lệnh mỗi lần, gọi đúng đường dẫn đầy đủ: `D:/Android/sdk/platform-tools/adb.exe ...` và `D:/Android/sdk/emulator/emulator.exe ...` (KHÔNG gõ `adb` trống, không PowerShell, không tiền tố env). `dotnet ...` chạy trực tiếp; lệnh chạy lâu (emulator, API) dùng run_in_background.
