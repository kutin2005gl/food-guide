# 41b — Kiểm task 41 trên emulator (chỉ test, không sửa code)

AVD `foodguide_api35`, emulator chạy `-read-only -no-window -no-snapshot -memory 2048`. Gọi adb/emulator trực tiếp (env đã đặt sẵn), không ghép lệnh. SDK 9.0.319 (global.json tạm đã có).
API tạm: cổng 5841, DB là BẢN SAO trong `../tmp-41/api` (không bao giờ mở DB thật), truyền `AzureTts:Key=dummy`. KHÔNG đụng API 5200, dashboard 5210, ngrok. Chỉ tắt process do mình mở; xong thì tắt emulator + API tạm.
Build APK trỏ tới API tạm (xem AppConfig.cs để biết cách đặt URL mà không sửa file được track).

Kiểm:
1. Mở tab Quán ăn lần đầu (online) rồi mở nguội lại: đo thời gian đến khi danh sách hiện (screenshot).
2. Mở tab Tour online → tắt mạng (airplane mode) → mở nguội app: danh sách Quán ăn + Tour + chi tiết tour vẫn hiện từ cache, tour ghi "LỘ TRÌNH ƯỚC LƯỢNG", không crash.
3. Bật mạng lại, bấm vào lại: dữ liệu làm mới.
4. Không cache + không mạng (clear app data): hiện trạng thái lỗi + nút Thử lại.
Nộp: vài screenshot + ĐÚNG 1 video tổng hợp `TONG-HOP.mp4` trong `.lead/evidence/41/`; report PASS/FAIL từng mục, lỗi nếu có, viết ra `.lead/reports/41b-emulator.md`.
