## Report: 43d — kiểm lại mục 4 của 43c

Ngày 2026-12-04. HEAD `d8d156d` + thay đổi chưa commit trong `tour-map.html` (`retryTiles()` dùng `setUrl(... '?retry=')`). Chỉ test, không sửa code, không commit.

### Kết quả

| Mục | Kết quả |
|---|---|
| "Thử lại" vẽ lại tile, lần 1 | **FAIL**: nền trắng sau 20 s và sau khoảng 60 s |
| "Thử lại" vẽ lại tile, lần 2 | **FAIL**: nền trắng sau 20 s |
| Mở tour online bình thường (sau `pm clear`) | **PASS**: tile, lộ trình 740 m, OSRM |

Cả hai lần: offline đúng tình huống (nền trắng, "LỘ TRÌNH ƯỚC LƯỢNG", thẻ lỗi). Bật mạng, ping được `tile.openstreetmap.de`, chờ 10 s, bấm "Thử lại": lộ trình cập nhật 740 m, thẻ lỗi ẩn, nền vẫn trắng.

Đối chứng ở lần 1: sau khi đã chấm FAIL, bấm `+` thì tile hiện ngay trong phiên đó. Mạng và tile server tải được.

Bản sửa có trong asset đã build (`obj/Debug/net9.0-android/assets/tour-map.html` dòng 186). Không mở APK để kiểm trực tiếp, và chưa xác nhận lúc chạy `retryTiles()` có được thực thi (code C# gọi nó khi `isMapReady`).

### Giả thuyết nguyên nhân (CHƯA kiểm chứng)
Theo trí nhớ về Leaflet 1.9.4, `GridLayer.redraw()` (được `setUrl` gọi) gán `_tileZoom` bằng `map.getZoom()` **không làm tròn**, còn `_setView()` thì có làm tròn. Map này dùng `zoomSnap: 0.25`, nên zoom có thể lẻ, URL tile thành dạng `/16.75/x/y.png` và tải lỗi. Điều này khớp với việc `redraw()` lẫn `setUrl()` đều trắng, còn bấm `+` thì hiện. Chưa đọc được source (WebFetch bị từ chối quyền) và chưa xem URL tile trên thiết bị.

Hướng thử: `tileLayer.setUrl(url, true); tileLayer.remove(); tileLayer.addTo(map);` (thêm lại layer đi qua `_setView`).

### Files changed
Không sửa code. Thêm report này và evidence trong `.lead/evidence/43/`.

### Commands + result
- `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android -c Debug -p:ApiBaseUrl=http://10.0.2.2:5841`: 0 error, 11 warning.
- Không chạy `dotnet test` (task chỉ test trên emulator).
- API tạm: `../tmp-43/api/app`, DB `../tmp-43/api/foodguide-43c.db`, key Azure giả. Lần chạy đầu lỗi vì thiếu `Jwt:Key`; chạy lại với key giả truyền qua tham số.
- AVD `foodguide_api35` `-read-only`; `adb install -r`, `cmd package compile -m speed`, `hide_error_dialogs=1`, `pm clear` nhiều lần.

### Bằng chứng (`.lead/evidence/43/`)
- `v2-00`, `v2-01`: khởi động, danh sách tour.
- Lần 1: `v2-02` offline, `v2-03` 20 s, `v2-04` 60 s, `v2-05` bấm `+` (chẩn đoán).
- Lần 2: `v2-06-run2-start`, `v2-07` offline, `v2-08` 20 s.
- `v2-09-online-control`.
- `TONG-HOP-v2.mp4` (khoảng 7,8 MB). **Chưa phát lại để kiểm** (`ffprobe` cần quyền).

### Lưu ý
- Có một lần thử lần 2 bị hỏng, không tính: app chưa lên, thao tác chạm rơi vào app Google của emulator (màn hình tìm kiếm). Đoạn đó **có trong video**; nên xem lại trước khi chia sẻ video.

### Dọn dẹp
Đã tắt emulator, API tạm 5841 và adb server do mình mở. Không đụng 5200, 5210, ngrok, DB thật. `tmp-43`, `global.json` còn nguyên.

### Open issues / questions for lead
- Mục 4 vẫn FAIL: chưa nên commit/merge thay đổi `retryTiles()` hiện tại như một bản sửa.
