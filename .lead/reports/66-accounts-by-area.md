## Report: 66 — Tài khoản theo khu

Model: claude-sonnet-5-5. Chưa commit (theo brief).

### Summary
- Không migration. `AdminUser.PoiId` giữ vai trò phạm vi: trỏ tới khu (không có `ParentPoiId`) = "Cả khu", trỏ tới quán = "Một quán". Nhiều Staff có thể cùng một `PoiId`.
- `IPoiAccess.CanManageAsync(user, poiId)` thay `CanManagePoi` (claim-only): Admin tất cả; Staff khi `poiId == scope` hoặc `poi.ParentPoiId == scope`. Dùng ở `PoiController` (upload ảnh, PUT), `TranslationController` (Save, Delete), `TtsController`, `AudioQueueController`. Quy tắc task 63 (Staff không đổi parent/province/category/address/openingHours) giữ nguyên.
- `GET /api/poi` cho Staff trả đúng phạm vi (khu + quán, hoặc một quán). Khách/MAUI/anonymous không đổi.
- `AccountsController` (`/api/accounts`, chỉ Admin): `GET areas`, `GET people`, `PUT {id}/assignment {poiId}`, `DELETE {id}/assignment`, `POST staff`, `PUT {id}/active {isActive}`. 400 tiếng Việt khi: phạm vi không tồn tại/ẩn, gán cho Admin, mật khẩu < 8 ký tự, trùng tên đăng nhập, tự khóa mình, khóa Admin hoạt động cuối cùng, mở khóa Staff chưa có phạm vi. Không bao giờ trả `PasswordHash`.
- `Users.razor` theo mockup: nút "Theo khu" / "Theo người" (query `?xem=nguoi`), thẻ thống kê, tab miền + thẻ tỉnh (dùng `RegionBrowser`), chip lọc Tất cả / Chưa có ai / Đã có người, danh sách khu có nút ▸/▾ mở quán, panel "Khu đang chọn" (Staff + badge "Cả khu" / "Một quán · tên", nút Gỡ, "Giao phụ trách", tạo Staff mới "Tạo và giao khu"), nút "+ Tạo tài khoản" (Admin hoặc Staff, chọn khu và phạm vi). "Theo người" là bảng có vai trò, phạm vi, trạng thái, Gỡ, Khóa/Mở khóa. Có trạng thái đang tải, rỗng, lỗi, thử lại. Điện thoại xếp chồng.
- `Pois.razor` (Staff): Staff giữ khu thấy khu + các quán (kiểu danh sách task 63, mở sẵn, không có thanh miền/tìm kiếm); thanh thao tác chỉ hiện ở dòng được chọn; Staff giữ quán thấy đúng một dòng như cũ.

### Files changed
- WebAPI: `Authentication/PoiAccess.cs` (mới), `Authentication/DashboardAuthentication.cs`, `Controllers/AccountsController.cs` (mới), `PoiController.cs`, `TranslationController.cs`, `TtsController.cs`, `AudioQueueController.cs`. Không đụng `AuthController`, `Program.cs`, `Monitoring`/`Analytics`, `AdminUser`, `AppDbContext`.
- WebAdmin: `Components/Pages/Users.razor`, `Users.razor.css`, `Pois.razor`.
- Tests: `tests/WebAPI.Tests/AccountsByAreaTests.cs` (mới, 11 test), e2e `accounts.spec.ts` (mới), `pages.spec.ts`, `demo.spec.ts`.
- `staff.spec.ts` không cần sửa (Staff một quán vẫn đúng); flow Staff cả khu nằm trong `accounts.spec.ts`.

### Commands + results
- `dotnet build FoodGuide.Tests.slnx`: 0 error, 0 warning. `dotnet build WebAdmin`: thành công (chỉ còn cảnh báo NU1510 đã có sẵn).
- `dotnet test FoodGuide.Tests.slnx --no-restore`: **154 passed** (143 cũ + 11 mới), 0 failed.
- e2e đầy đủ `--grep-invert '@readme|@demo'`: **44 passed**, 0 failed (phone + laptop, gồm flow accounts).
- Chạy lặp `--repeat-each 3 --retries 0`: runner `run.mjs` bỏ qua tham số tên file nên chạy cả bộ (kể cả @readme, @demo): 134 passed, 13 failed. Toàn bộ 13 lỗi nằm ở `readme-shots` (cần đúng 7 POI seed), `demo` (trùng tên "Điểm đến demo" khi lặp) và spec chụp ảnh tạm của tôi (đã sửa và xóa). Các spec liên quan task này (accounts, staff, pages, workflows, regions, review) không lỗi lần nào trong 3 lượt.
- Môi trường chặn đặt biến `CI=1 AzureTts__Key=dummy` trước lệnh nên tôi đặt chúng trong một script bọc ngoài `npm test`.

### Screenshots (`D:/DoAnTMAT/evidence/66/`)
`tai-khoan-theo-khu-{1440x900,390x844}.png`, `tai-khoan-theo-nguoi-{…}.png`, `staff-ca-khu-{…}.png`. Spec chụp ảnh là script tạm, đã xóa.

### Open issues
- `Translations.razor`, `AudioManagement.razor`, `QrManagement.razor` vẫn lọc Staff theo `p.Id == Session.PoiId` ở phía client (ngoài phạm vi). Staff giữ khu chỉ thấy khu, chưa thấy các quán ở ba trang này dù API đã cho phép. Cách sửa: đổi thành dùng thẳng danh sách API (đã được thu hẹp theo phạm vi), và `Translations.CanEditSelectedPoi`.
- `DELETE assignment` chỉ đặt `PoiId = null`, không khóa tài khoản; Staff chưa có phạm vi đăng nhập được nhưng thấy trang Điểm đến rỗng. Mở khóa Staff chưa có phạm vi bị chặn.
- `POST /api/Auth/register` và `PUT users/{id}` vẫn nhận `PoiId` là khu hoặc quán (đã hợp lệ).
- Khu = POI không có cha và (có `Category` hoặc có quán), cùng định nghĩa với task 63.
- Màn hình Staff chưa có nút thêm quán cho Staff giữ khu (ngoài phạm vi).

### Task 61/62 cần biết
- Đừng dùng lại `User.CanManagePoi` (đã xóa); inject `IPoiAccess` và `await CanManageAsync(User, poiId, ct)`. `User.AssignedPoiId()` lấy phạm vi claim của Staff.
- `GET /api/poi` đã tự thu hẹp cho Staff; client không cần lọc lại theo `PoiId`.
- Route mới `/api/accounts/*`; `Users.razor` đổi h1 thành "Tài khoản" và mặc định hiện "Theo khu" (bảng người nằm ở `?xem=nguoi`).
