# 43e — Kiểm lại mục 4 sau khi sửa theo 43d (chỉ test, KHÔNG sửa code)
Môi trường như .lead/tasks/43c-emulator.md. API tạm đã publish ở ../tmp-43/api/app (dùng lại, DB tạm trong ../tmp-43). Build lại APK từ working tree hiện tại.
Làm đúng cách tạo tình huống trong .lead/reports/43c-emulator.md mục 4: `pm clear` → mở app online → tab Tour (chưa mở chi tiết) → tắt mạng → mở chi tiết tour (nền trắng) → bật mạng, chờ ping được → bấm "Thử lại" → PASS nếu tile hiện trong ~20 s mà không zoom/không thoát ra vào lại. Chạy 2 lần.
Sau đó kiểm nhanh: mở tour online bình thường vẫn có tile.
Nộp screenshot + 1 video `TONG-HOP-v3.mp4` vào .lead/evidence/43/, report ngắn ra .lead/reports/43e-emulator.md. Xong tắt emulator + API tạm do mình mở.

## Cách gọi lệnh (bắt buộc)
Chỉ dùng tool Bash, một lệnh mỗi lần, đường dẫn đầy đủ: `D:/Android/sdk/platform-tools/adb.exe ...`, `D:/Android/sdk/emulator/emulator.exe ...`. `dotnet ...` chạy trực tiếp; lệnh chạy lâu dùng run_in_background.
Thêm: API tạm cần truyền Jwt:Key giả. Nếu mục 4 PASS thì chỉ cần 1 lần.
