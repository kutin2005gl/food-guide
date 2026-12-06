## Report: 55-admin-review-page

Worker: Claude Code `claude-sonnet-5-5`. Branch `claude/admin-review`. Chưa commit (đúng yêu cầu).

### Summary
Trang mới `/duyet-du-lieu` ("Duyệt dữ liệu"), chỉ Admin, dùng API task 54 (`GET /api/Poi/review`, `POST /{id}/verify`, `POST /{id}/reject`), không sửa API.

- Bộ lọc: trạng thái (Chưa duyệt / Đã loại), loại địa điểm, tỉnh/thành dạng nút có số đếm (`Tất cả (n)`, `Tỉnh (n)`). Lọc ở client, tải một lần theo trạng thái.
- Mỗi mục: tên, loại, tỉnh, địa chỉ, giờ mở cửa, mô tả, nguồn nhập (`DataSource`), danh sách nguồn tham khảo (chỉ http/https mới thành link, `target="_blank" rel="noopener noreferrer"`), khối cảnh báo (`Warnings`), trạng thái tọa độ.
- Bản đồ Leaflet (cùng tile `tile.openstreetmap.de` + attribution như Pois.razor): ghim kéo được, chạm bản đồ để đặt lại, vòng bán kính; ba ô số Vĩ độ / Kinh độ / Bán kính (m) đồng bộ hai chiều với bản đồ (bàn phím dùng ô số; ghim cũng focus được bằng Tab); nút "Khôi phục vị trí gốc".
- "Duyệt" / "Loại" đều có bước xác nhận trong trang (focus tự chuyển vào nút xác nhận, có "Hủy"). "Duyệt" chỉ gửi body lat/lng/radius khi có chỉnh sửa, không thì POST rỗng. Kết quả hiện ở `role="status"`; mục biến khỏi danh sách và tự chọn mục kế tiếp, không reload. 404 (đã được xử lý) → thông báo + tải lại; 403 do `DashboardApiClient` báo qua banner chung.
- Mục "Đã loại": chỉ xem (ẩn Duyệt/Loại, khóa ô số), vì API verify không bật lại `IsActive` (xem "Cần hỗ trợ").
- Staff: link menu ẩn; vào thẳng URL thấy "Bạn không có quyền truy cập trang này." (thêm vào `AuthGuard.AdminPages`; trang cũng tự kiểm tra `Session.IsAdmin`).
- Trạng thái loading (skeleton), lỗi (có "Thử lại"), rỗng, không khớp bộ lọc. Phone: xếp dọc, chọn mục thì cuộn xuống phần chi tiết.

Một lỗi thật đã tìm ra nhờ e2e và sửa: `fitBounds` animate chạy hai lần liên tiếp làm ghim lệch khỏi vị trí đúng (ghim nằm ngoài khung bản đồ, kéo không trúng). `review-map.js` dùng `animate: false`.

### Files changed
- `WebAdmin/Components/Pages/DataReview.razor` (mới), `DataReview.razor.css` (mới, CSS isolation)
- `WebAdmin/wwwroot/js/review-map.js` (mới, helper Leaflet)
- `WebAdmin/Components/App.razor` (thêm `<script src="js/review-map.js">`)
- `WebAdmin/Components/AuthGuard.razor` (thêm `DataReview` vào trang chỉ Admin)
- `WebAdmin/Components/Layout/NavMenu.razor` (mục "Duyệt dữ liệu" trong khối Admin)
- `tests/e2e/specs/review.spec.ts`, `tests/e2e/specs/review-seed.ts` (mới)
- `tests/e2e/specs/staff.spec.ts` (thêm `duyet-du-lieu` vào các route Staff bị chặn: không có link, vào thẳng URL ra "không có quyền")
- `tests/e2e/run.mjs` (truyền `E2E_DB` = đường dẫn SQLite tạm cho spec)
- `tests/e2e/README.md` (ghi chú Node ≥ 22.13 vì dùng `node:sqlite`)

### Commands run + result
- `dotnet build WebAdmin/WebAdmin.csproj --no-restore` → 0 errors, 1 warning (NU1510, có sẵn từ trước, không do thay đổi này).
- `dotnet test FoodGuide.Tests.slnx --no-restore` → Passed 109 / Failed 0.
- `cd tests/e2e && CI=1 AzureTts__Key=dummy npm test -- --grep-invert '@readme|@demo' --reporter=line --output=node_modules/.cache/pw` → **34 passed**, 0 failed, 0 flaky (1.3m).
- `--grep review --repeat-each=3` (6 lượt phone + laptop) → 6 passed, để kiểm tra độ ổn định của thao tác kéo ghim.

e2e `review.spec.ts` (phone + laptop): seed 2 POI `IsVerified=0` thẳng vào SQLite tạm (API chỉ tạo được POI đã duyệt) → đăng nhập, mở trang qua menu, kiểm tra số đếm tỉnh, chi tiết, link nguồn, cảnh báo, axe WCAG A/AA, tràn ngang → kéo ghim + đổi bán kính → xác nhận Hủy → Duyệt bằng Enter → `GET /api/Poi` công khai có POI với đúng lat/lng/radius đã chỉnh → Loại POI kia → không có trong API công khai → mục xuất hiện ở "Đã loại" không có nút Duyệt/Loại. Staff: `staff.spec.ts` kiểm tra không thấy link và bị chặn khi vào thẳng URL.

### Screenshots
`D:/DoAnTMAT/evidence/55/duyet-du-lieu-laptop.png` (1280×800) và `duyet-du-lieu-phone.png` (375×812). Spec ghi vào thư mục này khi đặt `E2E_EVIDENCE_DIR`; không đặt biến thì chỉ đính kèm vào kết quả Playwright. Ảnh là fullPage nên menu sticky bị vẽ lệch giữa trang (đặc điểm sẵn có của fullPage capture với layout hiện tại, giống các ảnh `@page` khác).

### Open issues / Cần hỗ trợ
1. **Geocode status không có trong API/DB**: entity `Poi` không lưu `geocode_status` (tool import bỏ các điểm `not_found`). Trang hiển thị "Chưa kiểm tra, đối chiếu trên bản đồ" / "Đã chỉnh, chưa lưu" thay cho geocode status. Nếu muốn hiện trạng thái geocode thật, cần thêm cột (migration + import tool) — ngoài phạm vi task này.
2. **Duyệt lại mục đã loại**: `POST /verify` chỉ đặt `IsVerified=true`, không đặt lại `IsActive=true`, nên duyệt một POI đã loại sẽ cho ra POI "đã duyệt nhưng vẫn ẩn". Vì vậy UI đặt mục "Đã loại" ở chế độ chỉ xem. Nếu muốn có "Khôi phục", API cần endpoint/hành vi bật lại `IsActive`.
3. Danh sách review trả toàn bộ entity `Poi` (không phân trang). Với vài trăm mục là ổn; nhiều hơn nên phân trang phía API.
4. Test mới yêu cầu Node ≥ 22.13 (`node:sqlite`, in cảnh báo "experimental"). CI hiện không có `.github` workflow trong worktree này, nếu CI dùng Node cũ hơn cần nâng.
5. Spec `pages.spec.ts` (audit từng trang) chưa thêm `/duyet-du-lieu` vì trang trống khi chưa seed; axe + tràn ngang của trang đã nằm trong `review.spec.ts`. Kiểm tra kích thước chạm 44×44 chưa tự động hóa cho trang này (các nút dùng `.fg-btn` có `min-height: var(--control)`).
