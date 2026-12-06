## Report: 65 – Thống kê v2 (lượt nghe theo tỉnh và khu)

Worker: Claude Code `claude-sonnet-5-5`. Không commit, không push.

### Summary
- Backend: 5 endpoint Admin-only mới dưới `/api/analytics/` (`overview`, `by-province`, `by-area`, `by-hour`, `unheard`). Các endpoint cũ giữ nguyên.
- Frontend: `Analytics.razor` viết lại theo mockup `ThongKe.dc.html`. Chỉ còn nội dung về hành vi khách. Đã bỏ biểu đồ tuần, heatmap, lịch sử sự kiện và "đang hoạt động".
- **Chưa làm được: chạy e2e và chụp screenshot.** Xem "Cần hỗ trợ".

### Quyết định thiết kế
- Controller mới `AnalyticsReportController` (`[Route("api/analytics")]`, Admin-only). Không sửa `AnalyticsController`, nên không đụng file task 64.
- `range`: `7d` | `30d` | `all`, mặc định `30d`. Giá trị khác trả 400.
  - Cửa sổ tính theo ngày lịch giờ VN (UTC+7), gồm cả hôm nay. Kỳ trước là N ngày liền trước đó.
  - `all` không có kỳ trước nên không có delta.
- Delta mỗi KPI: `{ value, previous, changePercent, direction }`. `direction` là `up` | `down` | `flat` | `new`, hoặc `null` với `all`. `new` là kỳ trước bằng 0.
- Roll-up: listen trên quán cộng vào khu (`ParentPoiId ?? Id`). Gom trong SQL theo `PoiId`, cộng dồn trong bộ nhớ, không N+1.
- Lọc tỉnh: WebAPI không dùng được `RegionCatalog`, vì class đó nằm trong WebAdmin. Nên `province` là tên tỉnh thô, lặp lại được (`&province=A&province=B`).
  - WebAdmin gom tên thô về khóa danh mục (`?tinh=`) và gửi các tên thô thuộc tỉnh hoặc miền đang chọn.
- `by-hour`: 24 cột theo giờ VN. Cao điểm là cửa sổ 3 giờ liên tiếp nhiều nhất, nhãn kiểu "18h–21h" (bucket 18, 19, 20), kèm `sharePercent`.
- `unheard`: chỉ khu có 0 lượt trong khoảng đã chọn. Lý do theo thứ tự "Chưa duyệt", "Thiếu bản dịch", "Thiếu audio". Không có lý do nào thì là "Chưa có khách ghé".
  - "Thiếu" nghĩa là có ít nhất một mã trong `SupportedLanguages` không có bản dịch hoặc audio của khu đó.
- Nghe TB chỉ tính các listen có `DurationSeconds > 0`. Nghe TB khác `avg-duration` cũ, vốn tính listen không có thời lượng là 0.
- "Thiết bị" = số `SessionId` khác nhau trên mọi event trong khoảng (không chỉ listen).
- `RegionBrowser` thêm tham số `ShowProvinces` (mặc định `true`, không đổi hành vi các trang khác). Khi `false` chỉ hiện tab miền, và bỏ `aria-controls` / `tabpanel`.
- Page: `?mien=` và `?tinh=` giữ lựa chọn như task 60. Bấm một tỉnh trong "Lượt nghe theo tỉnh" lọc cả trang, bấm lần nữa để bỏ chọn.
  - Delta có mũi tên và chữ ("Tăng 18% so với 7 ngày trước").
  - Biểu đồ giờ có bảng `visually-hidden` làm bản chữ.
  - Đủ trạng thái loading, rỗng ("Chưa có lượt nghe nào trong khoảng này") và lỗi (nút Thử lại).
  - Layout xếp dọc ở màn hình ≤ 992px.
- Tiêu đề trang đổi từ "Thống kê sử dụng app" thành "Thống kê" (đúng mockup). Đã sửa `pages.spec.ts` theo.

### Files changed
- `WebAPI/Controllers/AnalyticsReportController.cs` (mới)
- `tests/WebAPI.Tests/AnalyticsReportTests.cs` (mới)
- `WebAdmin/Components/Pages/Analytics.razor` (viết lại), `Analytics.razor.css` (viết lại)
- `WebAdmin/Components/Shared/RegionBrowser.razor` (thêm `ShowProvinces`)
- `tests/e2e/specs/analytics.spec.ts` (mới, flow đủ 4 bước theo brief)
- `tests/e2e/specs/analytics-seed.ts` (mới, seed `AnalyticsEvents` vào `E2E_DB`)
- `tests/e2e/specs/pages.spec.ts` (heading, `target` và `ready` của `/analytics`)

Không đụng: `MonitoringController`, `AuthController`, `Program.cs`, `Monitoring.razor`, `PoiController`, entities, `AppDbContext`, migrations (không có migration).

### Commands run + result
- `dotnet build FoodGuide.Tests.slnx`: 0 error, 0 warning.
- `dotnet build WebAdmin/WebAdmin.csproj`: 0 error. Còn 1 warning `NU1510` (Microsoft.Extensions.Http) đã có từ trước, không phải do task này.
- `dotnet test FoodGuide.Tests.slnx --no-restore`: **154 passed, 0 failed**.
  - Gồm 11 test mới trong `AnalyticsReportTests`, bao phủ:
    - roll-up quán → khu và top shop;
    - tỉnh có khu nhưng 0 lượt vẫn được liệt kê;
    - filter `range`, delta, `all` không có delta, mặc định `30d`, `range` sai trả 400;
    - bucket giờ theo UTC+7 và cao điểm (18h–21h, 83%), biểu đồ rỗng khi không có lượt nghe;
    - các lý do của `unheard`, gồm nhiều lý do, một lý do, và khu rời danh sách sau khi có lượt nghe;
    - Admin-only trên cả 5 endpoint: anonymous 401, Staff 403, Admin 200.
- e2e: **chưa chạy**.

### Cần hỗ trợ
- Cổng 5842 trống (kiểm tra bằng lệnh trong brief), nhưng harness từ chối cả hai cách chạy lệnh e2e:
  - Bash `CI=1 AzureTts__Key=dummy npm test ...` bị chặn vì cần phê duyệt;
  - PowerShell `$env:CI=...` bị chặn với lý do "modifies environment variables".
- Phiên này không tương tác nên không có ai phê duyệt.
- Vì vậy chưa có: số lượng e2e (pass/fail), kết quả `--repeat-each 3 --retries 0` cho `analytics.spec.ts` và `pages.spec.ts`, screenshot ở `D:/DoAnTMAT/evidence/65/` (1440×900 và 390×844), kiểm axe, kiểm touch target 44px.
- Lead cần chạy:
  - `cd tests/e2e && CI=1 AzureTts__Key=dummy npm test -- analytics.spec.ts pages.spec.ts --grep-invert '@readme|@demo' --repeat-each 3 --retries 0 --reporter=line --output=node_modules/.cache/pw`
  - rồi chạy toàn bộ e2e như brief.
- Phần e2e và UI mới chỉ qua `dotnet build`, chưa chạy thật. Rủi ro chính cần xem là selector trong `analytics.spec.ts` (heading → `xpath=..` → section) và axe trên trang mới.

### Open issues
- `docs/` và README chưa cập nhật (ngoài scope).
- `analytics.js` (`loadHeatmap`) không còn trang nào dùng, nhưng vẫn nằm trong `wwwroot/js` và còn được load. Để lead quyết định có xóa không.
- Trang `/translations` chưa nhận tham số POI, nên link "Khu chưa ai nghe" chỉ mở trang Nội dung chung.
