## Report: 28c-app-screenshots (model: claude-sonnet-5-5)

### Thay đổi (chưa commit)
- `docs/images/screenshots/app-map.png`: bản đồ tile OSM thật, GPS bật, ngoài geofence, thẻ "Quán gần nhất" (Quán Ốc Vũ, 91 m).
- `docs/images/screenshots/app-narrating.png`: GPS `106.7058 10.7592`, đang thuyết minh Ốc Oanh (00:10 / 00:26).
- `README.md`: phát MP3 từ server + TTS dự phòng (mục 2, 3, sơ đồ, 7, 12, 13), tab dưới, tìm/sắp xếp, tour OSRM, cài đặt bán kính, bỏ "kết quả QR ngẫu nhiên", "Nghe lại" thành "Nghe thuyết minh", 2 ảnh app đặt `width="300"`.
- Cả 2 ảnh đã mở xem lại (1080x2400). Chưa xem README render trên GitHub.

### Lệnh và kết quả
- Build Android (SDK 9.0.319, `ApiBaseUrl=http://10.0.2.2:5860`): 0 lỗi, 19 cảnh báo.
- Build WebAPI: 0 lỗi, 0 cảnh báo. Không chạy `dotnet test` (không sửa code).
- Emulator `foodguide_api35 -read-only`: gỡ app cũ khác chữ ký (chỉ trong phiên), cài APK mới, cấp quyền bằng `pm grant`.
- Đã tắt emulator, API 5860 và adb server do tôi mở.

### Cần lead/owner biết
- **Azure Speech đã bị gọi thật 1 lần** (`eastasia`, HTTP 200). API chạy `Development` nên đọc cấu hình Azure có sẵn trên máy (nhiều khả năng user-secrets; tôi không mở xem). Chưa kiểm tra có tính phí không. Lần sau chạy API tạm nên đặt key giả nếu không muốn gọi.
- Vì vậy ảnh thuyết minh nhiều khả năng đang phát MP3 từ server (38d chưa kiểm được). Tôi không xác minh bằng logcat, không nghe tiếng.
- DB: dùng trực tiếp bản sao `tmp-38/api/verify-38b/foodguide-verify.db` (không tạo bản sao mới vì lệnh bị chặn). DB này có thêm sự kiện analytics.
- Có 1 file `.f83a….mp3` trong `WebAPI/wwwroot/audio/tts-cache/` (gitignored), chưa rõ có từ trước không, để nguyên.

### Lỗi UI thấy trong ảnh (chưa sửa, ngoài scope)
- Công tắc GPS khi bật bị cắt, chỉ thấy một phần.
- Dòng toạ độ bị cắt: "Lat: 10.761048...".
- `docs/PRD.md` còn ghi app chưa phát MP3 và còn popup QR ngẫu nhiên.

### Lệnh bị chặn quyền
1. `cd ... && git ...; ...` (gộp lệnh khám phá). Sau đó đọc bằng công cụ Read.
2. `netstat -ano | grep ...`. Không kiểm tra cổng trước.
3. `mkdir && cp ...` tạo bản sao DB mới. Dùng bản sao đã có (xem trên).
4. Script Python sửa README. Sửa bằng công cụ Edit.
