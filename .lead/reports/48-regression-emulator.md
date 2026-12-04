# 48 — Kiểm thử hồi quy app Android (2026-12-04)

Chỉ test, không sửa code. Model: Claude Sonnet 5.5.

**Kết luận:** 9/9 mục PASS khi app đã chạy ổn định. Có **1 vấn đề cần lưu ý**: lần mở đầu tiên ngay sau khi emulator boot, app bị **ANR 2 lần** và bản đồ không tải được (mục "Vấn đề" bên dưới).

## Môi trường
- AVD `foodguide_api35`, `-read-only -no-window -no-snapshot -memory 2048`, màn 1080×2340.
- APK có sẵn (build 08:43, `ApiBaseUrl=http://10.0.2.2:5848`), không build lại.
- API tạm `../tmp-48/api/app` cổng 5848, DB `../tmp-48/FoodGuide.db`, Azure key giả.
- DB seed không có ảnh quán, nên tôi upload 2 ảnh vào DB tạm qua `POST /api/poi/{1,2}/upload-image` (dùng screenshot trong `docs/images/screenshots`, vì vậy "ảnh quán" trông giống bản đồ).
- Quyền vị trí/thông báo/camera được cấp sẵn (`install -g`, `pm grant`) nên **chưa test hộp thoại xin quyền**.

## Kết quả

| # | Mục | Kết quả | Ghi chú | Ảnh |
|---|---|---|---|---|
| 1 | Mở app sau `pm clear`, tab Bản đồ | PASS (xem Vấn đề) | Cold start 8,8 s; tile + 7 POI hiện, hết overlay. App không có đăng nhập. | `01-map.png` |
| 2 | Quán ăn, ảnh, chi tiết, nghe | PASS | Ảnh POI 1, 2 tải được qua `/images/pois`; POI không ảnh dùng hình mặc định. API log `Azure Speech returned HTTP 401` → app phát bằng TTS của máy (AudioTrack `started`, nhãn "ĐANG PHÁT"). Không nghe được bằng tai vì `-no-window`. | `02-*.png` |
| 3 | Tour list + chi tiết | PASS | Lộ trình OSRM, 740 m · ~10 phút, 7 điểm dừng, mô tả "khoảng 740 m". | `03-*.png` |
| 4 | Đổi ngôn ngữ | PASS | Chọn English + "Save settings" → menu, Places, Tours đổi; đổi lại Tiếng Việt được. Phải bấm nút Lưu ở cuối trang. | `04-*.png` |
| 5 | GPS `geo fix` → Ốc Oanh | PASS | Bật GPS 09:06:34.9 → xếp hàng phát `6_vi` 09:06:40.9: **khoảng 6 s**. Tự thuyết minh Ốc Oanh, marker đổi màu. | `05-*.png` |
| 6 | Deep link | PASS | `foodguide://poi/4` mở đúng Quán Ốc Thảo. `poi/abc` bị bỏ qua (giữ màn cũ, không báo gì), không crash. Chỉ test khi app đang chạy, **chưa test deep link lúc app đóng**. | `06-*.png` |
| 7 | Offline mở nguội | PASS | Tắt wifi + data: bản đồ (tile cache), 7 quán, tour hiện; tour ghi "LỘ TRÌNH ƯỚC LƯỢNG" (550 m) + "Thử lại". Bật mạng, bấm "Thử lại" → lộ trình thật 740 m. | `07-*.png` |
| 8 | Analytics, không 429 | PASS | `/api/analytics/events`: `poi_listen` (POI 2, 6), `enter_poi`, `location_update`. `/api/usage/summary`: appOpens 3, uniqueUsers 2 (có 2 lần `pm clear`). Không có HTTP 429 trong logcat và API log (các dòng khớp "429" là thread id / kích thước tham số). | — |
| 9 | Crash | PASS | `logcat -b crash` rỗng (buffer được xoá lúc ~09:00); dropbox không có `data_app_crash` của app. | — |

## Vấn đề: ANR và bản đồ lỗi ở lần chạy đầu

Bước tái hiện (xảy ra trong phiên này, chưa thử tái hiện lại từ đầu):
1. Boot emulator lạnh, cài APK, mở app ngay (load average khoảng 18–25).
2. Lần mở đầu (cold start 28 s): "Đã tải 0 POI", "Không tải được bản đồ". Lúc đó mạng emulator còn đang cấu hình (log `netd` lỗi route lúc 08:53).
3. `force-stop`, mở lại: có 7 POI, bản đồ vẫn lỗi, rồi hiện "FoodGuideApp isn't responding".
   - 08:55:46 `failed to complete startup`
   - 08:56:31 `Input dispatching timed out`
4. Hộp thoại ANR không đóng được bằng `input tap` vào "Wait". Stack main thread lấy sau đó đang rảnh (`epoll`), không thấy deadlock.
5. Khi load xuống khoảng 3: `force-stop` + `pm clear` + mở lại → chạy bình thường, không ANR thêm trong suốt phần còn lại.

Đánh giá (suy đoán, chưa chứng minh): do emulator quá tải, vì cùng lúc System UI và nhiều app hệ thống cũng ANR. **Nút "Thử lại" của bản đồ chính chưa được kiểm** (bị hộp thoại ANR che). Nên mở thử một lần trên máy thật trước khi release.

## Ghi nhận nhỏ (không chặn merge)
- Tiếng Anh: huy hiệu ghi "1 TOURS" (`04-tour-en.png`).
- Tên và mô tả tour vẫn tiếng Việt khi chọn English.
- `/api/analytics/summary` trả `appOpens: 0` trong khi `/api/usage/summary` trả 3. Chưa kiểm tra có phải do thiết kế hay không.

## Bằng chứng
- `D:/DoAnTMAT/evidence/48/`: screenshot và **1 video `TONG-HOP.mp4`** (11 MB, quay liên tục từ khoảng 09:00 đến 09:11).
- Video **không có** đoạn lỗi lần chạy đầu: bản quay đó bị ngắt khi `adb root`. Video mở đầu bằng hộp thoại ANR còn sót lại, sau đó là lượt chạy sạch.
- `01-first-open.png` là ảnh lần đầu (hộp thoại "System UI isn't responding").

## Dọn dẹp
- Đã tắt emulator và API tạm (cổng 5848 không còn phản hồi). Không đụng 5200, 5210, ngrok, DB thật.
- Đã chạy `adb root` trên emulator `-read-only` để lấy stack khi ANR.
- adb server (tự khởi động khi chạy lệnh đầu tiên) vẫn đang chạy.
- `../tmp-48` (DB tạm, ảnh upload) còn nguyên. `global.json` tạm không commit. Không commit gì.
