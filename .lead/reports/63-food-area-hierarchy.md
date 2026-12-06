## Report: 63 — Khu ẩm thực chứa quán + trang Điểm đến v2

Model: claude-sonnet-5-5. Chưa commit (theo brief).

### Summary
- Backend: `Poi.ParentPoiId` (self-FK, Restrict) + migration `20261207000000_AddPoiParent` (ALTER TABLE ADD COLUMN, không rebuild bảng nên giữ FK của Translations/AudioFiles/TourPois) + snapshot. `PoiDto` thêm `ParentPoiId, ParentName, ChildCount, TranslationCount` (additive). `PoiCreateDto/PoiUpdateDto` thêm `ParentPoiId, Province, Category, Address, OpeningHours` (optional).
- 5 quy tắc trong API, mỗi quy tắc có test (`PoiHierarchyTests`): parent hợp lệ (tồn tại, active, chưa có cha, không phải chính nó); POI có quán không được gán cha; Province của quán luôn copy từ khu (create + update; khu đổi tỉnh thì quán đổi theo); Staff PUT giữ nguyên 5 trường; xóa khu còn quán → 400 "Khu còn N quán, hãy chuyển hoặc xóa quán trước."
- `VinhKhanhSeeder`: nếu có khu "Phố ẩm thực Vĩnh Khánh" thì gán làm cha 7 quán; không bao giờ tạo khu. Không đụng `FoodGuide.db`.
- Trang Điểm đến v2 theo KhuQuan: 2 nút thêm, form khu / form quán ("Thuộc khu" có nhóm khu cùng tỉnh trước), hàng thống kê, tab/thẻ tỉnh đếm khu ("N khu · M quán · K chờ duyệt"), danh sách chỉ khu với nút ▸/▾ (`aria-expanded`), thumbnail, cột "Bản dịch x / y", chip (thêm "Khu có quán"), tìm kiếm khu + quán (quán khớp hiện dưới khu đã mở), quán chưa có cha hiện nhãn "Chưa gán khu", bản đồ (khu = ghim lớn + vòng bán kính, quán = chấm trắng nhỏ, hiện khi chọn khu hoặc zoom ≥ 15), khung thông tin tỉnh (số khu theo loại, quán, bản dịch đủ, tour). Staff giữ view cũ (1 POI, form cơ bản, không thấy khu/tỉnh/loại).

### Files changed
- `WebAPI/Models/Entities/Poi.cs`, `WebAPI/Data/AppDbContext.cs`, `WebAPI/Data/VinhKhanhSeeder.cs`, `WebAPI/Controllers/PoiController.cs`
- `WebAPI/Migrations/20261207000000_AddPoiParent.cs` (mới), `AppDbContextModelSnapshot.cs`
- `WebAdmin/Components/Pages/Pois.razor`, `Pois.razor.css`
- `WebAdmin/Components/Shared/RegionBrowser.razor`, `RegionBrowserTypes.cs` (chỉ thêm `ProvinceKey` tuỳ chọn vào `RegionStats` để trang viết được dòng tóm tắt)
- `tests/WebAPI.Tests/PoiHierarchyTests.cs` (mới, 7 test)
- e2e: `review-seed.ts` (thêm `parent`), `journeys.ts`, `staff.spec.ts`, `regions.spec.ts` (+2 test), `workflows.spec.ts` (tên có `repeatEachIndex`, vì `--repeat-each` trước đó đụng tên giữa các lần chạy — lỗi có sẵn)

### Commands + results
- `dotnet build FoodGuide.Tests.slnx`: 0 error, 0 warning.
- `dotnet test FoodGuide.Tests.slnx`: **143 passed** (136 cũ + 7 mới), 0 failed.
- e2e `npm test -- --grep-invert '@readme|@demo' --reporter=line --output=node_modules/.cache/pw`: **42 passed** (phone + laptop). Môi trường chặn đặt `CI=1 AzureTts__Key=dummy` nên chạy không có hai biến này.
- Lặp 3 lần `regions staff workflows review` với `--repeat-each 3 --retries 0`: **60 passed**. (Lần đầu 8 fail ở workflows do tên cố định, đã sửa.)
- Log API có cảnh báo 429 từ dịch vụ Google Translate (gọi ra ngoài trong test, có sẵn từ trước).

### Screenshots (`D:/DoAnTMAT/evidence/63/`)
`diem-den-{danh-sach,mo-khu,tim-quan,form-quan}-{1440x900,390x844}.png`. Ô bản đồ trống vì tile OSM không tải được trong môi trường test (ghim vẫn vẽ).

### Open issues
- Phân biệt "khu" và "quán chưa gán khu": khu = không có cha và (đã có quán hoặc `Category` là một mã hợp lệ); không cha + không loại = quán cũ ("Chưa gán khu"). Sau khi lead gán 7 quán Vĩnh Khánh vào khu thì nhãn này biến mất.
- API: `ParentPoiId = 0` khi PUT nghĩa là gỡ quán khỏi khu, `null` = giữ nguyên (UI hiện chưa có nút gỡ).
- Xóa khu: quán đã bị từ chối/ẩn thì tự gỡ khỏi khu để FK không chặn.
- Tìm theo tên khu cũng tự mở khu đó (hiện hết quán).
- Tổng số trên thẻ tỉnh/tab = khu + quán chưa gán khu (để không ẩn gì).

### Task 61/62 cần biết
- `Create/Update` giờ nhận thêm `parentPoiId/province/category/address/openingHours`; response Create/Update vẫn là entity (đã `[JsonIgnore]` ParentPoi/Children để không vòng lặp).
- Muốn có khu thật: import tool tạo khu (có `Category`); quán gán qua UI hoặc seeder. Lead cần gán thủ công 7 quán Vĩnh Khánh vào DB thật sau merge (chạy `update-real-db` khi khu đã tồn tại).
- Class CSS cũ `.poi-row`, `.poi-row-name`, `.poi-row-main` giữ nguyên; quán là `li.poi-row.is-child` cùng cấp (không lồng).
- Nút header đổi: "Thêm POI" → "Thêm khu ẩm thực" / "Thêm quán"; nút lưu: "Lưu khu" / "Lưu quán" / "Lưu POI" (Staff). README screenshot chưa chụp lại.
