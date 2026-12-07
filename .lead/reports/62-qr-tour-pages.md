## Report: 62 — Mã QR + Tour v2, luật "một tour chỉ gồm điểm cùng một tỉnh"

Model: claude-sonnet-5-5. Chưa commit (theo brief). Worktree `wt-claude-qr-tour`, nhánh `claude/qr-tour`.

### Summary
- **Backend (TourController)**: `POST/PUT /api/Tour` kiểm các điểm dừng khi lưu: phải tồn tại, đang hoạt động và **cùng một tỉnh/thành** (so sánh đã chuẩn hóa). Quán lấy tỉnh của khu chứa nó (sau task 63 hai giá trị này đã trùng, nhưng khu mới là nguồn đúng nếu dữ liệu lệch). 400 tiếng Việt:
  - lẫn tỉnh: `Tour chỉ gồm điểm trong cùng một tỉnh/thành. Đang có: TP. Hồ Chí Minh, Đà Nẵng.`
  - điểm đã ngừng: `Tour chứa điểm đã ngừng hoạt động: <tên>.`
  - điểm không tồn tại: giữ nguyên `Tour chứa POI không tồn tại.`
  Luật chỉ áp khi **lưu**. `GET /api/Tour` và DTO không đổi, nên tour cũ lẫn tỉnh vẫn đọc bình thường và app MAUI không bị ảnh hưởng. Tỉnh trống được coi là một nhóm "Chưa rõ tỉnh" (tất cả trống = hợp lệ như trước).
- **`WebAPI/Services/ProvinceName.cs`** (mới): chuẩn hóa tên tỉnh (bỏ dấu, bỏ "Thành phố/Tỉnh/TP.", gộp khoảng trắng, vài tên cũ: Sài Gòn, Quảng Nam, Hội An, Thừa Thiên Huế, Đắc Lắk…). Cùng quy tắc với `RegionCatalog` của WebAdmin; WebAPI không tham chiếu WebAdmin nên có bản riêng (nợ kỹ thuật nhỏ: hai bản cần giữ đồng bộ, xem Open issues).
- **Trang Mã QR** theo mockup `MaQR`: tab miền + thẻ tỉnh (`RegionBrowser`, `?mien=&tinh=`), ô "Tìm khắp cả nước", nhóm **khu ▸ quán** (tiêu đề nhóm + số mã), mỗi mã có ảnh QR, "Tải PNG" (`<a download>`), "Sao chép link", "Mở trang giới thiệu". Chọn nhiều: ô tích từng mã, "Chọn tất cả N mã của <tỉnh>", "Bỏ chọn tất cả", nút "In N mã đã chọn" → bản xem trước khi in (dialog, mỗi mã một thẻ, tên POI dưới QR, "In ngay", "Đóng bản in", Escape đóng, focus vào nút đóng). `@media print` ẩn menu và mọi thứ ngoài bản in, lưới 3 cột. Nội dung QR/URL (`/api/Qr/{id}` → `{PublicBaseUrl}/p/{id}`) **không đổi**. Chỉ hiện điểm đã duyệt. Ảnh QR nạp lười (chỉ phần đang hiện, tối đa 6 yêu cầu song song, phân trang 24 mã + "Xem thêm"; trước đây nạp tuần tự toàn bộ). Staff: bỏ lọc `Session.PoiId` phía client, dùng danh sách đã thu hẹp của API (khu + quán), không có thanh miền/tìm kiếm.
- **Trang Tour** theo mockup `Tour`: tab miền + thẻ tỉnh ("N tour · M điểm đã duyệt" / "… chưa có tour nào"), danh sách tour lọc theo tỉnh/miền, "Tạo tour" tạo trong tỉnh đang chọn (chưa chọn tỉnh → thông báo nhắc, không mở khung). Khung chỉnh sửa: breadcrumb "Miền › Tỉnh", tên/mô tả, nhãn "Đang hiện trên app" / "Chưa lưu", "N điểm dừng · theo thứ tự đi" với nút Đưa lên / Đưa xuống / Bỏ (bàn phím đầy đủ, focus giữ nguyên sau khi đổi chỗ, thông báo vị trí mới qua `role=status`), "Thêm điểm (chỉ ở <tỉnh>)" mở bộ chọn **chỉ điểm của tỉnh đó**, nhóm khu ▸ quán, có ô tìm. Sơ đồ lộ trình (SVG, chiếu tọa độ giữ tỉ lệ) + "<tỉnh> · khoảng X đi bộ" (haversine giữa các điểm liên tiếp). "Dịch lại tự động khi lưu tour" là checkbox thật khi sửa (API đã có cờ `Retranslate`); khi tạo mới chỉ là dòng thông tin (API dịch tự động tour mới). Bản dịch từng ngôn ngữ giữ nguyên, gom vào `<details>`. "Lưu tour" hiện **thông báo 400 của API ngay trong khung** (`role=alert`). Tour cũ lẫn tỉnh: mở ra thấy điểm lạc tỉnh được đánh dấu "Ngoài <tỉnh>", lưu thì API từ chối, bỏ điểm đó là lưu được. Xóa tour có bước xác nhận. Staff: xem tour ở chế độ chỉ đọc. Thêm trạng thái tải/rỗng/lỗi tiếng Việt.
- Shared mới: `WebAdmin/Services/PoiGrouping.cs` (`PoiNode`, `PoiGrouping.Build` gom khu ▸ quán, `GeoMath` haversine + định dạng độ dài "1,2 km").

### Files changed
- WebAPI: `Controllers/TourController.cs`, `Services/ProvinceName.cs` (mới). `QrController` và DTO **không đổi**.
- WebAdmin: `Components/Pages/QrManagement.razor` + `.css`, `Components/Pages/TourManagement.razor` + `.css`, `Services/PoiGrouping.cs` (mới).
- Tests: `tests/WebAPI.Tests/TourProvinceRuleTests.cs` (mới, 10 test), `PoiGroupingTests.cs` (mới, 9 test), `WebAPI.Tests.csproj` (liên kết thêm `PoiGrouping.cs`, như đã làm với `RegionCatalog.cs`).
- e2e: `specs/tour-qr.spec.ts` (mới, 3 flow), `journeys.ts` (viết lại `createAndReorderTour` + `seedTourPois`), `workflows.spec.ts`, `pages.spec.ts`, `staff.spec.ts`, `demo.spec.ts`, `tests/e2e/README.md` (2 dòng).
- Report này. Không đụng `Translations.razor`, `AudioManagement.razor`, `Pois.razor`, `Users.razor`, migration, MAUI.

### Commands + results
- `dotnet build FoodGuide.Tests.slnx`: **0 error, 0 warning**. `dotnet build WebAdmin/WebAdmin.csproj`: thành công (chỉ còn cảnh báo NU1510 có sẵn từ trước).
- `dotnet test FoodGuide.Tests.slnx --no-restore`: **202 passed**, 0 failed (trước task: 183 + 19 mới của task này; phần còn lại do các merge trước).
  - Test luật tỉnh: lẫn tỉnh bị chặn (cả POST lẫn PUT, dữ liệu cũ không đổi), cùng tỉnh được chấp nhận (kể cả tên viết khác: "thành phố  hồ chí minh", "Sài Gòn"), quán lấy tỉnh của khu, điểm đã ngừng bị chặn, tour cũ lẫn tỉnh vẫn liệt kê cho khách và admin, chuẩn hóa tên tỉnh (6 ca).
- e2e đầy đủ `--grep-invert '@readme|@demo'`: **52 passed**, 0 failed (phone + laptop). Runner chỉ cho đặt `CI=1 AzureTts__Key=dummy` qua một script bọc nằm ngoài repo (shell chặn đặt biến trực tiếp).
- Lặp 3 lần `tour-qr workflows pages staff --repeat-each 3 --retries 0`: **114 passed**, 0 failed. (Chạy trước ba chỉnh CSS thuần giao diện cuối cùng: căn đều tiêu đề thẻ QR, caption sơ đồ trên điện thoại, lưới QR một cột trên điện thoại; sau đó đã chạy lại build, `dotnet test` 202 passed và e2e đầy đủ 52 passed.)
- 4 flow brief yêu cầu (tên gắn tag theo từng lần chạy):
  1. Tạo tour 3 điểm cùng tỉnh, đổi thứ tự (cả bằng bàn phím, kiểm focus), lưu (POST 200), sửa thêm một lần, lưu (PUT 200) — `workflows.spec.ts` + `journeys.ts`.
  2. Không thể thêm điểm tỉnh khác: bộ chọn không có điểm Sơn La khi tạo tour Lạng Sơn, và cả khi sửa tour cũ lẫn tỉnh — `journeys.ts`, `tour-qr.spec.ts`.
  3. Yêu cầu lẫn tỉnh qua API trả 400 đúng câu; tour cũ lẫn tỉnh lưu → thông báo hiện inline; bỏ điểm lạc tỉnh rồi lưu được — `tour-qr.spec.ts`.
  4. Chọn 2 mã → "In 2 mã đã chọn" → bản in đúng 2 thẻ, tên dưới QR, ảnh QR tải được; `emulateMedia('print')` xác nhận chỉ còn bản in; Escape đóng. Thêm: "Chọn tất cả N mã của Lai Châu" — `tour-qr.spec.ts`.
- Axe (WCAG A/AA) trên các trạng thái audit trang không mở tới: khung sửa tour (bộ chọn + lỗi API), QR theo tỉnh, bản in — đều sạch. Audit trang `/tours`, `/qr` (không tràn ngang, mục tiêu chạm ≥ 44 px, axe) đều qua. Axe đã bắt hai lỗi thật trong lúc làm (đã sửa): dùng nhầm `--fg-primary-ink` (màu trắng) làm màu link, và nhãn "Ngoài tỉnh" thiếu tương phản.

### Screenshots (`D:/DoAnTMAT/evidence/62/`, 1440×900 và 390×844)
`tour-danh-sach-*`, `tour-chinh-sua-*`, `tour-tao-moi-*`, `ma-qr-tinh-*`, `ma-qr-da-chon-*`, `ma-qr-ban-in-*`. Chụp bằng spec tạm (đã xóa khỏi repo). Ghi chú: ảnh `fullPage` trên điện thoại có thanh menu cố định chèn giữa trang — đó là hiện tượng của ảnh chụp cả trang, không phải lỗi giao diện.

### Open issues / quyết định cho lead
1. **Số đếm trên tab/thẻ tỉnh của trang Tour là số điểm đã duyệt, không phải số tour** như mockup (mockup đếm tour). `RegionBrowser` chỉ biết đếm các mục có trong `Entries`, mà một tỉnh chưa có tour (Cần Thơ "0 tour") vẫn phải hiện thẻ. Số tour nằm ở dòng phụ ("1 tour · 8 điểm đã duyệt"). Muốn đúng mockup cần thêm tham số vào `RegionBrowser` (ngoài phạm vi task này).
2. **Hai bản chuẩn hóa tên tỉnh** (`ProvinceName` ở WebAPI, `RegionCatalog` ở WebAdmin) cần đồng bộ khi thêm tên cũ/biệt danh. Có thể gộp vào `Shared/` sau.
3. Tỉnh lạ không nằm trong danh mục 34 tỉnh: WebAdmin gom vào "Chưa rõ tỉnh" còn API coi là các tỉnh riêng. Hệ quả: bộ chọn có thể liệt kê lẫn hai tỉnh lạ khác nhau, API sẽ từ chối và thông báo hiện inline (không mất dữ liệu).
4. Tour của Staff: API không trả tỉnh nên tỉnh của tour được suy ra từ các điểm Staff nhìn thấy; tour nằm ngoài phạm vi hiện nhãn "Chưa rõ tỉnh". Staff chỉ xem, không sửa.
5. Sơ đồ lộ trình là SVG đơn giản (không có nền bản đồ/tile), đúng tinh thần mockup; nếu muốn bản đồ Leaflet thật thì là task riêng.
6. QR chỉ liệt kê điểm đã duyệt (trước đây liệt kê cả điểm chờ duyệt — mã của điểm chưa duyệt dẫn tới trang mà khách chưa xem được).
7. Log API có cảnh báo 429 của dịch vụ Google Translate khi test (gọi ra ngoài, có sẵn từ trước).
8. Chưa chụp lại ảnh README.
