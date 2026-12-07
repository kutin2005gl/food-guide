# 41b — Kiểm task 41 trên emulator

Ngày 2026-12-04. Commit `6d6e05c`, nhánh `codex/app-offline`. Chỉ test, không sửa file được track, không commit.

## Môi trường
- AVD `foodguide_api35`, `-read-only -no-window -no-snapshot -memory 2048`, thêm `-no-audio -no-boot-anim`.
- APK Debug, SDK 9.0.319, `-p:ApiBaseUrl=...` trỏ API tạm cổng 5841. Build 0 error, 11 warning (bằng report task 41).
- API tạm: `AzureTts:Key=dummy`, DB `tmp-41/api/foodguide-41b.db`.

## Kết quả

| # | Mục | Kết quả |
|---|---|---|
| 1 | Thời gian hiện danh sách Quán ăn | **FAIL / chưa chứng minh được là nhanh** |
| 2 | Offline mở nguội đọc từ cache | **PASS** |
| 3 | Có mạng lại thì làm mới | **PASS** (chỉ xác nhận qua file cache) |
| 4 | Không cache + không mạng | **PASS** |

### 1. Thời gian (tính từ lúc tap tab, đo bằng screenshot nên là mốc xấp xỉ)
- Mở lần đầu sau `pm clear`, đang quay màn hình (tab Bản đồ đã kịp tải và cache POI): +3.5 s vẫn ở Bản đồ; đến +13.9 s đã có danh sách (mốc thô).
- Mở nguội lại, đang quay: spinner ở +5.7 s và +8.5 s; có danh sách ở +20.3 s.
- Mở nguội lại, không quay, đã có `poi-cache.json`: +6.5 s vẫn ở Bản đồ, +9.0 s spinner, **+10.9 s có danh sách**.
- Đối chứng, tab Cài đặt (trang tĩnh): +7.2 s vẫn trang cũ, đổi trang khoảng +8.4 s (suy từ dung lượng screenshot). Vậy phần lớn độ trễ có vẻ do emulator + Debug build dựng trang, không phải do tải dữ liệu.
- Dù có cache, spinner vẫn hiện khoảng 2 s.
- Muốn kết luận phải đo lại trên máy thật hoặc bản Release.
- Ảnh: `01`, `02-*`, `05`.

### 2. Offline (airplane mode, mở nguội)
- Quán ăn: đủ 7 quán, khoảng cách "Chưa rõ". Tour: có danh sách.
- Chi tiết tour (lần chạy đó chưa mở online lần nào): "LỘ TRÌNH ƯỚC LƯỢNG", 550 m ~7 phút, có thẻ lỗi + Thử lại.
- Không crash. Ảnh `06`–`08`, có trong video.

### 3. Có mạng lại
- Vào lại tab: `poi-cache.json` và `tour-cache.json` được ghi lại lúc 04:13. Ảnh `09`, `10`.
- Nội dung trên màn hình không đổi vì DB không được sửa (lệnh `sqlite3` sửa DB tạm bị chặn quyền, không tìm cách vòng). Chưa thấy bằng mắt dữ liệu mới thay dữ liệu cũ.

### 4. `pm clear` + offline
- Quán ăn: "Chưa có quán nào" + "Không tải được danh sách quán. Kiểm tra kết nối mạng rồi thử lại." + Thử lại. Bật mạng, bấm Thử lại → tải được. Ảnh `11`, `13`.
- Tour: "Không tải được danh sách tour" + Thử lại. Ảnh `12`. **Chưa bấm** nút Thử lại ở danh sách tour.

## Lỗi

### BUG: bản đồ chi tiết tour kẹt "Đang tải lộ trình…"
- Tái hiện: `pm clear` → mở app online (chưa mở chi tiết tour) → bật airplane → mở chi tiết tour. Bản đồ kẹt, trong khi thẻ lỗi đã hiện. Bật mạng, bấm Thử lại: số liệu cập nhật (740 m ~10 phút, thẻ lỗi ẩn) nhưng bản đồ vẫn kẹt. Thoát ra vào lại thì bản đồ hiện.
- Nguyên nhân (theo đọc code):
  - `mobile-app/FoodGuideApp/Resources/Raw/tour-map.html` (dòng 6, 55) tải Leaflet từ CDN `unpkg.com`; offline và không có sẵn trong cache WebView thì không chạy được.
  - `mobile-app/FoodGuideApp/TourDetailPage.xaml.cs:74-79`: cờ `isMapSourceLoaded` được đặt trước khi biết tải thành công, nên Thử lại không nạp lại HTML.
- Gợi ý: đóng gói Leaflet vào app, hoặc cho Thử lại nạp lại WebView khi bản đồ chưa sẵn sàng.
- Ảnh `14`, `15`, `16`.

### ANR lúc khởi động (chưa rõ nguyên nhân)
- "FoodGuideApp isn't responding" xảy ra nhiều lần khi mở nguội (trace `/data/anr` 03:55–04:05): `Input dispatching timed out` khoảng 5 s; các trace đã xem (03:55, 03:58, 04:05) main thread đang rảnh (`nativePollOnce`) lúc dump.
- Phần lớn khi đang quay màn hình, nhưng có ít nhất 1 lần không quay.
- Sau `adb reboot` emulator thì không còn ANR mới, kể cả khi quay.
- Nghi do emulator chậm + Debug build, **chưa chứng minh**. Nên thử trên máy thật. Ảnh `03`.

### Nhỏ
- Lỗi tải danh sách quán nhưng tiêu đề ghi "Chưa có quán nào", dễ hiểu nhầm là không có dữ liệu.
- Mô tả tour ghi "khoảng 1,5 km", app tính 740 m (OSRM) / 550 m (ước lượng).
- Khoảng cách 12439 km là do vị trí mặc định của emulator, không phải lỗi app.

## Khác với brief / thao tác thêm trên emulator
- DB tạm **không phải bản sao**: `../tmp-41/api` trống nên API tự tạo DB mới có seed (7 quán, 1 tour). Không mở DB thật.
- Thêm cờ `-no-audio -no-boot-anim`.
- Để xử lý ANR: `adb root`; bật `hide_error_dialogs` (đã xoá lại); force-stop vài app Google; AOT compile app (`cmd package compile -m speed`, có thể ảnh hưởng số đo thời gian); reboot emulator 1 lần.

## Bằng chứng (`.lead/evidence/41/`)
- Screenshot `01`–`16`.
- `TONG-HOP.mp4` (một video, khoảng 3.2 MB): không cache + offline → Thử lại → Tour online → offline từ cache → bug bản đồ kẹt → mở lại → mở nguội online/offline. **Không có** đoạn đo thời gian mở lần đầu (xem screenshot). Mới kiểm file có header `moov`, chưa phát lại để xem.

## Dọn dẹp
Đã tắt emulator, API tạm 5841 và adb server do mình mở. Không đụng API 5200, dashboard 5210, ngrok. `global.json` và file task giữ nguyên (untracked). `tmp-41` còn lại.
