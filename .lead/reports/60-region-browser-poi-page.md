## Report: 60 — RegionBrowser + trang Điểm đến (style B)

Model: claude-sonnet-5-5. Chưa commit (theo brief).

### Summary
- API: `PoiDto` thêm `Province, Category, Address, OpeningHours, IsVerified` (nullable, additive), điền trong `ToPoiDto`.
- `RegionCatalog` (34 tỉnh sau sáp nhập: 15 Bắc / 11 Trung / 8 Nam), so khớp khoan dung (bỏ "Thành phố/Tỉnh/TP", không phân biệt hoa-thường-dấu), Hội An → Đà Nẵng, null/không rõ → "Chưa rõ tỉnh" (vẫn hiện, nằm cuối).
- Component dùng chung `RegionBrowser` (tabs có số đếm, thẻ tỉnh có progress bar + dòng tóm tắt, `role=tab`/`aria-selected`, `aria-pressed`, ghi `?mien=&tinh=`).
- `Pois.razor` viết lại theo mockup B: tìm khắp cả nước (không dấu cũng được), RegionBrowser, bản đồ + danh sách, chip lọc, "⋯" menu, 20 dòng + "Xem thêm", ghim xanh đậm (#00704a) / cam sáng (#e08a5c) + chú thích. Staff: không có thanh miền/tìm kiếm/chip/⋯, actions hiện sẵn.

### Files changed
- `WebAPI/Controllers/PoiController.cs`
- `WebAdmin/Services/RegionCatalog.cs` (mới, kèm `PoiCategories`)
- `WebAdmin/Components/Shared/RegionBrowser.razor`, `.razor.css`, `RegionBrowserTypes.cs` (mới)
- `WebAdmin/Components/Pages/Pois.razor`, `Pois.razor.css`
- `tests/WebAPI.Tests/RegionCatalogTests.cs` (mới), `PoiReviewTests.cs` (+1 test), `WebAPI.Tests.csproj` (link source `RegionCatalog.cs`; không reference WebAdmin để tránh trùng `Program`)
- e2e: `regions.spec.ts` (mới), `review-seed.ts` (thêm `seedPois`, `verified`), `fixtures.ts`, `pages.spec.ts`, `journeys.ts`, `workflows.spec.ts`, `staff.spec.ts`
- Ghi chú: `Shared/Models/PoiDto.cs` rỗng (0 byte); DTO thật nằm trong `PoiController.cs`, nên sửa ở đó.

### Commands + results
- `dotnet build FoodGuide.Tests.slnx`: 0 error, 0 warning. (WebAdmin riêng có NU1510 cũ về `Microsoft.Extensions.Http`, không do task này.)
- `dotnet test FoodGuide.Tests.slnx --no-restore`: **136 passed**, 0 failed.
- e2e `npm test -- --grep-invert '@readme|@demo'`: **38 passed** (phone + laptop; gồm 4 test mới). Lưu ý: môi trường chặn `CI=1 AzureTts__Key=dummy` làm tiền tố nên chạy không có hai biến này, runner vẫn chạy bình thường. Lần chạy đầu có 3 fail do selector/test data của chính spec mới, đã sửa.

### Screenshots (`D:/DoAnTMAT/evidence/60/`)
`diem-den-toan-quoc-{1440x900,390x844}.png`, `diem-den-ha-noi-{…}.png`, `diem-den-ha-noi-menu-{…}.png`

### Lưu ý cho lead / task 61, 62
- **Dùng `RegionBrowser`**: `<RegionBrowser Entries Selection SelectionChanged Summary Id />`. `Entries` = `RegionBrowserEntry(provinceRaw, RegionMetric.First|Second|Other)`. Trang giữ `RegionSelection`, và phải đọc query: `[SupplyParameterFromQuery(Name="mien")] Mien`, `Tinh` rồi `selection = RegionSelection.FromQuery(Mien, Tinh)` trong `OnParametersSet`. Component tự ghi query (`PersistInQuery`). Đặt `Id` khác nhau nếu nhiều thanh trên một trang. Lọc theo `RegionCatalog.Resolve(p.Province)`.
- Session đăng nhập nằm theo circuit, nên **reload trang → về /login → /pois (mất query)**. Query vẫn đúng với link nội bộ/Back; test dùng link in-app. Muốn giữ sau reload phải sửa Login (ngoài phạm vi).
- Footer bản đồ (chú thích + "Căn giữa") nằm dưới bản đồ thay vì chồng lên (tránh đè control Leaflet). Bỏ bottom-sheet cũ trên phone.
- POI tạo từ form chưa có tỉnh → sau khi lưu trang về Toàn quốc và chọn POI đó.
- Heading trang đổi "Điểm tham quan" → "Điểm đến" (cập nhật `poiHeading` trong fixtures). README screenshot cũ chưa chụp lại.
- Danh sách Toàn quốc sắp theo tỉnh rồi tên; POI seed Vĩnh Khánh (chưa có tỉnh) nằm cuối nên spec tìm chúng bằng ô tìm kiếm.

### Open issues
- Không có.
