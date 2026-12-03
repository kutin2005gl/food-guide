# Task 28c: ảnh app cho README

Bạn là WORKER (bỏ qua vai lead trong CLAUDE.md). Tiết kiệm token.

1. Đọc `git grep -n screenshots README.md` để biết README cần ảnh app nào (khung 4 ảnh, `docs/images/screenshots/`).
2. Build app Android từ worktree này (đã merge develop) theo `.lead/reports/34-app-behavior.md` (SDK .NET 9.0.319, ApiBaseUrl `http://10.0.2.2:5860`).
3. API tạm port 5860 + bản sao DB trong `../tmp-38`. Emulator `foodguide_api35` thêm `-read-only -no-window -no-snapshot -memory 2048`. Gọi adb/emulator trực tiếp bằng đường dẫn `D:/Android/sdk/...`, không đặt biến phía trước, không PowerShell.
4. Chụp `app-map.png` (bản đồ, tile thật đã tải) và `app-narrating.png` (bật GPS, `adb emu geo fix 106.7058 10.7592`, đang thuyết minh). Ghi vào `docs/images/screenshots/`. Mở xem lại ảnh trước khi nộp.
5. Rà README mục ảnh/mô tả app cho khớp giao diện mới. Chỉ sửa README.md và ảnh. Không commit. Tắt process bạn mở.
Report ngắn `.lead/reports/28c-app-screenshots.md`. Lệnh bị chặn thì ghi lại, đừng lách.
