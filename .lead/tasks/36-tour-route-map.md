# 36: Bản đồ lộ trình Tour trong app (Claude Code)

- **Worker:** Claude Code CLI, `claude-opus-5-5` (UI + Leaflet JS trong WebView, cần đẹp và đúng). Owner chốt 2026-12-03: "phải có 1 lộ trình rõ".
- **Context:** `docs/PRD.md`, `DESIGN.md`, `mobile-app/FoodGuideApp/TourDetailPage.xaml(.cs)`, `Services/TourApiService.cs`, cách MainPage nhúng Leaflet (`MainPage.xaml.cs`, raw string `LeafletHtmlContent`, tile `https://tile.openstreetmap.de/{z}/{x}/{y}.png`), DTO tour trong `Shared/`.
- **Làm:** trên trang chi tiết Tour thêm bản đồ (WebView + Leaflet) ở trên danh sách điểm:
  - marker đánh số 1..n theo thứ tự trong tour (màu `#00704a`, viền đậm theo DESIGN.md), popup tên quán;
  - **đường đi bộ thật** nối các điểm theo thứ tự: gọi OSRM foot profile `https://routing.openstreetmap.de/routed-foot/route/v1/foot/{lng,lat;lng,lat;...}?overview=full&geometries=geojson` (gọi từ JS trong WebView hoặc từ C# rồi truyền vào); nếu lỗi/timeout (≤5 s) thì vẽ đường thẳng nét đứt + ghi chú nhỏ "Lộ trình ước lượng";
  - hiển thị tổng quãng đường + thời gian đi bộ ước tính (từ OSRM, hoặc tự tính ~4.5 km/h khi fallback);
  - fitBounds vừa khít toàn tour; chạm một điểm trong danh sách → bản đồ zoom tới marker đó;
  - nhãn tiếng Việt, không hard-code URL API của mình (OSRM/tile là dịch vụ công khai thì để hằng số có tên rõ).
- **Scope:** CHỈ `TourDetailPage.xaml`, `TourDetailPage.xaml.cs`, file mới trong `mobile-app/FoodGuideApp/` nếu cần (vd `Services/TourRouteService.cs`, `Resources/Raw/tour-map.html`). KHÔNG sửa `MainPage.*`, `SettingsPage.*`, `QrScannerPage.*`, `App.xaml*`, `Platforms/*` (task 34 đang sửa song song).
- **Tự kiểm:** render HTML bản đồ (với 7 POI Vĩnh Khánh thật: lấy từ `http://localhost:5200/api/tour` và `/api/poi` — chỉ ĐỌC) trong Chromium của Playwright (`D:/DoAnTMAT/feature_update/wt-agy-readme/tests/e2e/node_modules/playwright`, ESM dùng `file:///`), chụp `.lead/evidence/36/route.png` và `route-fallback.png` (giả lập OSRM lỗi), TỰ MỞ XEM. KHÔNG dùng emulator (task 34 đang dùng). Build: `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android` — nếu lỗi NETSDK1147 (môi trường) thì ghi lại, không sửa môi trường.
- **Acceptance:** 2 ảnh evidence đã xem; commit trên `claude/tour-route` (`feat(app): ...`), KHÔNG push. Cùng lỗi sau 2 lần → dừng, ghi "Cần hỗ trợ".
- **Report (tiếng Việt, cuối output):** files changed, lệnh + kết quả, việc còn mở.
