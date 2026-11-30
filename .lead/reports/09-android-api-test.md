## Report: 09

- Summary: app Android chạy đúng với API mới. Các request ẩn danh của app (POI, tour, analytics, usage) không bị lỗi 401/403. Tìm được các bug có sẵn trong app (bên dưới).
- Agent: Lead (không dùng worker).
- Files changed: `.lead/` only.
- Môi trường: `develop` tại `24a2771`; AVD `foodguide_api35` headless (`-no-audio`, swiftshader); API tạm `http://localhost:5821` với bản sao database (4 POI, 2 tour).
- Build: `dotnet build ... -f net9.0-android -p:ApiBaseUrl=http://10.0.2.2:5821`: 0 error, 25 warning (bằng baseline).
- Cài app bằng `adb install --no-incremental`. Bản cài incremental mặc định làm app ANR và package bị gỡ.

### Đạt
| Phần | Kết quả |
|---|---|
| Trang chủ | Tải 4 POI; bản đồ hiện 3 marker (1 POI có toạ độ sai nên bị bỏ) |
| Danh sách POI | 4 POI, ảnh tải được (gồm webp) |
| Chi tiết POI | Ảnh, tên, mô tả, khoảng cách đúng; nút "Dừng" đổi trạng thái; gửi analytics thành công |
| Tour | 2 tour, thứ tự điểm đúng; mở được POI từ tour; POI toạ độ sai hiện hộp thoại lỗi |
| Cài đặt | Bán kính ngoài 5–100 m bị chặn; lưu được bán kính; chọn ngôn ngữ bằng radio button rồi lưu: giao diện và nội dung POI đổi sang English |
| GPS giả lập (`adb emu geo fix`) | Cập nhật vị trí, nhận POI gần nhất, vào geofence thì xếp hàng audio; foreground service bật khi theo dõi và tắt khi dừng; có event `enter_poi`, `location_update` trong database |
| Offline | Tắt API: danh sách POI lấy từ cache (4 POI) |
| Quét QR | Chỉ tới hộp thoại xin quyền camera |

### Bug tìm được (chưa sửa)
1. **Deep link crash:** `foodguide://poi/2` làm app crash (`ClassNotFoundException`). `AndroidManifest.xml` khai báo activity `crc64bdb9c38958c20c7c.MainActivity`, class thật là `crc6481273a562b5173fb.MainActivity`; `MainActivity` cũng chưa xử lý intent.
2. Cài đặt: chạm vào thẻ ngôn ngữ không chọn được, phải bấm đúng radio button.
3. Dịch thiếu: khi chọn English, nhiều chữ vẫn là tiếng Việt (phụ đề trang POI và Tour, "Chạm để xem chi tiết", chữ ở trang chủ và bản đồ, nhãn tab).
4. Audio: Google TTS báo lỗi `-7` nhưng app vẫn hiện "Đã phát xong" và gửi event `poi_listen`.
5. Dữ liệu: POI id 6 có latitude `160`. Cần kiểm tra API có validate toạ độ không.
6. Nhỏ: sau khi dừng theo dõi, nhãn "LIVE" và dòng "Đang thuyết minh" vẫn còn.
7. Offline: trang Tour không có cache, chỉ hiện "Chưa có dữ liệu tour".

### Chưa test được
- Quét QR thật (emulator headless không có ảnh QR cho camera).
- Nghe âm thanh (`-no-audio`) và audio focus.
- Tile bản đồ (máy không resolve được `tile.openstreetmap.org`).
- Theo dõi GPS khi app ở background, thiết bị thật, bản Release.
- Nội dung zh/ko/ja/fr; tác động của bán kính đã lưu lên geofence.
- MAUI Windows với API mới.

### Ghi chú
- App nhiều lần "isn't responding" trên emulator. Máy host chỉ còn 0,6–0,8 GB RAM, main thread của app ở trạng thái idle khi kiểm tra, nên nhiều khả năng do emulator chậm. Chưa chứng minh được, cần kiểm tra trên thiết bị thật.
