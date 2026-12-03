# 43c — Kiểm task 43 trên emulator

Ngày 2026-12-04. Commit `d8d156d`, nhánh `codex/app-small-fixes`. Chỉ test, không sửa file được track, không commit.

## Môi trường
- AVD `foodguide_api35`, `-read-only -no-window -no-snapshot -memory 2048 -no-audio -no-boot-anim`.
- APK Debug build lại từ HEAD, `ApiBaseUrl=http://10.0.2.2:5841`: 0 error, 11 warning.
- API tạm cổng 5841: publish lại từ HEAD vào `../tmp-43/api/app` (chạy `dotnet publish` từ `tmp-43` vì `global.json` tạm ghim SDK 9). DB mới có seed `tmp-43/api/foodguide-43c.db`, `AzureTts:Key=dummy`, `Region=dummy`.

## Kết quả

| # | Mục | Kết quả |
|---|---|---|
| 1 | Tab Bản đồ online: tile + marker, chuyển tab, đổi ngôn ngữ | **PASS** |
| 2 | Chi tiết tour online: bản đồ + lộ trình | **PASS** |
| 3 | Không tải được Leaflet: báo lỗi + Thử lại | **PASS** |
| 4 | "Thử lại" vẽ lại tile tour | **FAIL** (2/2 lần) |
| 5 | Hàng đợi sự kiện | **PASS** (đổi thao tác, xem dưới) |

### 1
7 marker + tile hiện, overlay "Đang tải bản đồ…" đã mất (chỉ chụp sau khi tải xong, không chụp được lúc overlay đang hiện). Chuyển tab rồi quay lại vẫn hiện. Đổi sang English (bấm "Lưu cài đặt"): nhãn đổi, bản đồ vẫn hiện; sau đó đổi lại tiếng Việt. App không có đăng nhập, chạy ở chế độ khách. Ảnh `01`, `02`, `04`.

### 2
740 m ~10 phút, 7 điểm, có tile, ghi nguồn OSRM. Ảnh `07`.

### 3
force-stop → `run-as com.companyname.foodguideapp rm -rf cache app_webview` → tắt wifi + data → mở app: "Không tải được bản đồ" + "Thử lại" ("Đã tải 7 POI (cache)"). Bật mạng → Thử lại: bản đồ + marker hiện. Ảnh `08`, `09`.

### 4 — FAIL
Cách tạo tình huống (như 41d, vì tour đã xem online thì tile nằm sẵn trong cache): `pm clear` → mở app online → tab Tour (chưa mở chi tiết) → tắt mạng → mở chi tiết tour → nền trắng, "LỘ TRÌNH ƯỚC LƯỢNG", thẻ lỗi.

Bật mạng → "Thử lại" ở thẻ lỗi: lộ trình cập nhật 740 m, thẻ lỗi ẩn, **nền vẫn trắng**.
- Lần 1: chờ 15 s sau khi bật mạng; trắng ít nhất khoảng 70 s sau khi bấm. Ảnh `15`–`17`.
- Lần 2: chờ 45 s sau khi bật mạng (ping được `tile.openstreetmap.de`); sau 60 s vẫn trắng. Ảnh `19`, `20`.

Đối chứng: thoát ra vào lại → tile hiện (ảnh `18`, lần 1). Ở lần 2, bấm `+` → tile hiện; bấm nút xem toàn tour → tile ở zoom ban đầu cũng hiện (ảnh `21`, `22`). Vậy WebView tải được tile, nhưng `retryTiles()` (`tileLayer?.redraw()`) không làm tile hiện lại.

Nguyên nhân **chưa xác định**. Chưa kiểm được `retryTiles()` có thực sự chạy hay không (logcat đã lọc không có dòng nào liên quan). Gợi ý để lead thử: gọi redraw **sau** khi `renderTour`/`resetMap` xong, hoặc gỡ và tạo lại tile layer, hoặc nạp lại WebView.

Ghi nhận thêm: lộ trình ước lượng (offline) không ghi "OSRM" ở góc bản đồ, đúng mục tiêu 2 của task 43.

### 5 — PASS
Brief ghi "mở chi tiết một quán", nhưng theo code thao tác đó **không ghi sự kiện nào** (chỉ `app_open`, `qr_scan`, `enter_poi`, `listen`, `location`). Mở chi tiết offline: file không đổi. Bấm "Nghe thuyết minh" offline ra "LỖI ÂM THANH" (ảnh `12`). Vì vậy dùng GPS giả lập (`emu geo fix`), cấp quyền bằng `pm grant`.

- Offline, GPS vào vùng quán 1: file có `app_open` + `enter_poi` (PoiId 1). Không có `location`; logcat có `[TRACKING SEND] /api/analytics/event: Connection failure` nhiều lần (gồm các lần gửi location). Sau đó file có thêm `listen` (28 s, thuyết minh tự phát theo geofence).
- Bật mạng, chưa có sự kiện mới: file vẫn còn 3 sự kiện.
- GPS sang quán 3: file thành `[]`. Theo code, chỉ xoá khi server trả `2xx`. Không đối chiếu DB nên **chưa kiểm** bản ghi trùng.
- "Dần": chỉ đọc trước và sau, không thấy trạng thái trung gian.

Ảnh `10`–`14`. Nội dung file chỉ có trong output lệnh, không nằm trong ảnh.

## Ghi nhận khác
- Hàng đợi chỉ gửi bù khi có sự kiện mới hoặc mở lại app, không tự gửi khi có mạng lại (đúng mô tả report 43).
- Có một hộp thoại "System UI isn't responding" lúc khởi động đầu (emulator). Sau đó bật `hide_error_dialogs`, nên ANR nếu có về sau sẽ không hiện.
- Một lệnh `logcat | grep` in "Segmentation fault" (lệnh shell trên emulator), chưa tìm hiểu.
- Tab Bản đồ khi bật GPS lúc offline có vùng chưa có tile (ảnh `13`); chưa kiểm nó có tự vẽ lại khi có mạng không.

## Thao tác thêm trên emulator (phiên `-read-only`)
Gỡ app cũ rồi cài APK mới; `cmd package compile -m speed`; `hide_error_dialogs=1`; `location_mode=3`; `pm grant` 4 quyền; `pm clear` 2 lần.

## Bằng chứng (`.lead/evidence/43/`)
- Screenshot `00`–`22`.
- `TONG-HOP.mp4` (khoảng 8,7 MB, một lần quay liên tục từ khoảng 05:56 đến 06:14). **Chưa phát lại để kiểm**.

## Dọn dẹp
Đã tắt emulator, API tạm 5841 và adb server do mình mở. Không đụng 5200, 5210, ngrok, DB thật. `tmp-43`, `global.json` còn nguyên.
