# 41d — Kiểm nhanh bản đồ tour trên emulator

Ngày 2026-12-04. Commit `928c300`, nhánh `codex/app-offline`. Chỉ test, không sửa file được track, không commit.

## Môi trường
- AVD `foodguide_api35`, `-read-only -no-window -no-snapshot -memory 2048 -no-audio -no-boot-anim`.
- APK Debug build lại từ HEAD, `ApiBaseUrl=http://10.0.2.2:5841`: 0 error, 11 warning.
- API tạm cổng 5841: bản publish có sẵn `tmp-41/api/app` (không build lại; 2 commit cuối không đổi file WebAPI), DB tạm `tmp-41/api/foodguide-41b.db`, `AzureTts:Key=dummy`.

## Kết quả

| # | Mục | Kết quả |
|---|---|---|
| 1 | Online: bản đồ + lộ trình hiện, vào lại vẫn hiện | **PASS** (2 lần chạy) |
| 2 | Đúng kịch bản brief: offline phải hiện "Không tải được bản đồ" | **FAIL so với kỳ vọng** (2 lần chạy) |
| 2b | Biến thể: xoá cache WebView để ép Leaflet không tải được | **PASS** (1 lần) |
| 3 | Không cache + offline: "Không tải được danh sách quán" | **PASS** |

### 1. Online
740 m ~10 phút, 7 điểm, có nền bản đồ, không kẹt, không có thẻ lỗi. Ảnh `v2-01`, `v2-02`.

### 2. `pm clear` → online → airplane → mở chi tiết tour
- Không hiện "Không tải được bản đồ". Bản đồ khởi tạo được: marker + đường ước lượng, nhãn "LỘ TRÌNH ƯỚC LƯỢNG", **nền trắng**; thẻ "Không tải được lộ trình" + Thử lại; 550 m ~7 phút. Không kẹt "Đang tải". Ảnh `v2-03`.
- Nhiều khả năng do WebView đã cache Leaflet khi tab Bản đồ tải online lúc khởi động (suy luận; 2b ủng hộ). Nghĩa là kỳ vọng trong brief không đúng với tình huống này, nhánh lỗi không được kích hoạt.
- Bật mạng → Thử lại: lộ trình OSRM 740 m, thẻ lỗi ẩn, **nền bản đồ vẫn trắng** → xem Lỗi 1. Ảnh `v2-04`.
- Thoát ra vào lại: nền hiện đủ. Ảnh `v2-05`.

### 2b. Biến thể (ngoài brief)
- Chạy ngay sau mục 2 (không `pm clear` lại, nên còn cache POI + tour): thoát ra vào lại chi tiết online → force-stop → `rm -rf cache/WebView` (cần `adb root`) → airplane → mở app → Tour → chi tiết. App bị ANR một lần giữa chừng (xem Lỗi 2).
- Hiện "Không tải được bản đồ" + Thử lại. Ảnh `v2-07`.
- Bật mạng → Thử lại (trên bản đồ) → nền, marker, lộ trình hiện đủ, thẻ lỗi lộ trình cũng ẩn. Ảnh `v2-08`.
- Mốc "tối đa ~10 s": **chưa đo chính xác**. Ảnh chụp khoảng 16 s sau khi tap đã thấy lỗi; code đặt timeout 10 s.

### 3. `pm clear` + offline → tab Quán ăn
Tiêu đề "Không tải được danh sách quán" + "Kiểm tra kết nối mạng rồi thử lại." + Thử lại. Ảnh `v2-09`.

## Lỗi / ghi nhận
1. **Nền bản đồ tour vẫn trắng sau khi có mạng + Thử lại** (khi Leaflet đã khởi tạo lúc offline). Sau Thử lại khoảng 20–25 s vẫn trắng; vào lại mới hiện. Theo code: `isMapReady = true` nên Thử lại không nạp lại WebView (`TourDetailPage.xaml.cs:76`), và `tour-map.html:79` không xử lý `tileerror`/vẽ lại tile. Gợi ý (chưa thử): giữ tham chiếu tile layer và gọi `redraw()` khi render lại lộ trình.
2. **ANR "FoodGuideApp isn't responding"** khi mở nguội offline ở 2b (đang quay màn hình). Bấm Wait không hết sau hơn 1 phút, phải force-stop; lần mở sau chạy được. Giống ghi nhận 41b, chưa rõ nguyên nhân (emulator chậm + Debug build là nghi ngờ). Chưa lấy trace. Ảnh `v2-06`.
3. Nhỏ: tab Bản đồ (trang chủ) khi offline và không có cache Leaflet thì trống trơn, không báo lỗi.
4. Nhỏ: lộ trình ước lượng vẫn ghi nguồn "OSRM" ở góc bản đồ (`tour-map.html:81`).

## Thao tác thêm / khác brief
- AVD đã có sẵn bản app khác chữ ký → `adb uninstall` rồi cài (emulator `-read-only`).
- `adb root` và xoá cache WebView trong emulator tạm (cho 2b).
- `netstat`, `ffmpeg` bị chặn quyền, đã bỏ qua.
- Video đầu bị hỏng do `adb root` khởi động lại adbd; đã quay lại toàn bộ và ghi đè file hỏng. Ảnh `v2-01`…`v2-05` thuộc lần chạy đầu, `v2-07`…`v2-09` thuộc lần quay lại.

## Bằng chứng (`.lead/evidence/41/`)
- Screenshot `v2-01`…`v2-09`.
- `TONG-HOP-v2.mp4` (khoảng 7 MB): mục 1 → 2 → 2b (có đoạn ANR) → 3. Đã kiểm có `moov`, **chưa phát lại để xem**.

## Dọn dẹp
Đã tắt emulator, API tạm 5841, adb server do mình mở. Không đụng API 5200, dashboard 5210, ngrok. `global.json`, file task và `tmp-41` giữ nguyên.
