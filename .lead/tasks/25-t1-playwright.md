# 25 (T1): Playwright E2E cho WebAdmin: video + WCAG + responsive (Codex)

- **Goal:** bộ test E2E chạy local, quay video, kiểm tra WCAG AA và responsive cho WebAdmin (CHỈ giao diện sáng; không còn dark mode/toggle).
- **Context:** `PRODUCT.md`, `DESIGN.md`, `WebAdmin/Components/Pages/*.razor`, `WebAdmin/appsettings.json` (`Api:BaseUrl`), `tests/WebAPI.Tests/ApiFactory.cs` (cách seed admin), `AGENTS.md`.
- **Scope:** thư mục mới `tests/e2e/**` (Playwright Node/TypeScript: package.json, lockfile, playwright.config, specs, script chạy), `.gitignore` (thêm output của Playwright), `README` riêng `tests/e2e/README.md`. KHÔNG đổi code WebAPI/WebAdmin; nếu thấy bug UI/a11y thì ghi vào report kèm ảnh, không sửa. Không thêm vào CI (để lead quyết sau).
- **Môi trường:** tự khởi động API + WebAdmin bằng `dotnet run` ở cổng riêng 58xx (KHÔNG dùng 5000/5110/5200/5210/5310), DB SQLite tạm trong thư mục temp (env `ConnectionStrings__DefaultConnection`), mật khẩu admin seed qua env `SeedAdmin__Password` (giá trị test, không commit mật khẩu thật). Script tự tắt process mình tạo khi xong. Không đụng `WebAPI/FoodGuide.db`.
- **Việc:**
  1. Specs: đăng nhập; Tổng quan; Điểm đến (danh sách + bản đồ + form thêm/sửa POI); Tour (tạo tour 2 POI, sửa thứ tự); Mã QR; Thống kê; Giám sát; Tài khoản; đăng xuất. Kiểm tra trạng thái loading/empty/error ở ít nhất 1 trang (vd. API tắt -> thẻ lỗi + "Thử lại").
  2. Responsive: viewport 375x812 và 1280x800 cho mọi trang: không tràn ngang (`scrollWidth <= clientWidth`), menu dùng được trên phone, mục tiêu chạm >= 44px cho nút chính.
  3. WCAG: `@axe-core/playwright` tag wcag2a/wcag2aa trên mọi trang (cả 2 viewport); báo cáo vi phạm theo trang (contrast, label, landmark...). Kiểm tra tab/focus-visible trên form đăng nhập.
  4. Video: `recordVideo` cho mọi test + screenshot full-page mỗi trang x viewport. Lưu tất cả vào `.lead/evidence/t1/` (đã git-ignore; KHÔNG commit video/ảnh).
  5. Tile bản đồ OSM không tải được trên máy này: chặn/mock request tile để test không phụ thuộc mạng; ghi rõ.
- **Acceptance:** `cd tests/e2e && npm ci && npx playwright install chromium && npm test` chạy hết, test chức năng pass; vi phạm axe được ghi (test a11y có thể đánh dấu fail nhưng phải liệt kê); `dotnet build` không bị ảnh hưởng.
- **Report:** `.lead/reports/25-t1-playwright.md`: lệnh chạy, số test pass/fail, bảng vi phạm WCAG theo trang (rule, số node, mức độ), lỗi responsive, đường dẫn video/ảnh trong `.lead/evidence/t1/`, phần không test được.

## Vòng 2 (lead review, 2026-12-03)
Cảm ơn bạn, vòng 1 tốt (26/30 pass, không tràn ngang, chạm >= 44px). Nhánh đã merge develop mới: có fix Tour (#35, POST/PUT trả DTO) và trang đăng nhập không còn menu khi chưa đăng nhập (#37). Nhờ bạn:
1. **Một video tổng hợp (owner yêu cầu):** thêm một spec demo chạy liền mạch theo thứ tự: đăng nhập -> Tổng quan -> Điểm đến (thêm + sửa POI) -> Tour (tạo 2 POI, đổi thứ tự) -> Mã QR -> Thống kê -> Giám sát -> Tài khoản -> đăng xuất, ở viewport laptop 1280x800, có dừng ngắn (~1s) mỗi trang để người xem kịp nhìn. Xuất video về đúng một file `.lead/evidence/t1/TONG-HOP.webm`. Các test còn lại đặt `video: 'retain-on-failure'`. Xoá output cũ trong `.lead/evidence/t1/` trước khi chạy lại.
2. Cập nhật spec cho 2 thay đổi trên: Tour create/update phải trả 200 + body đúng thứ tự POI; trang đăng nhập không có sidebar/thanh dưới (assert không có link "Tổng quan" khi chưa đăng nhập).
3. **Sửa 4 lỗi axe** (scope mở rộng: được sửa CSS/markup tối thiểu trong `WebAdmin/` cho đúng 4 lỗi này, giữ nguyên token màu trong DESIGN.md, chỉ dùng màu sáng): `color-contrast` ở Tài khoản (laptop + phone) và Điểm đến (laptop); `scrollable-region-focusable` ở Giám sát (phone, vd. thêm `tabindex="0"` + `role="region"` + `aria-label` cho vùng cuộn). Ghi rõ phần tử và màu trước/sau trong report.
4. Kiểm tra lại vấn đề bản đồ POI đôi khi cần bấm "Căn giữa": nếu tái hiện ổn định thì ghi nguyên nhân khả dĩ (vd. `invalidateSize` sau khi hiện lại), KHÔNG sửa trong task này.
- **Acceptance:** `npm test` pass toàn bộ (cả axe); `dotnet build WebAdmin` 0 error; `dotnet test tests/WebAPI.Tests` pass.
- **Report:** ghi đè `.lead/reports/25-t1-playwright.md` (thêm mục Vòng 2): kết quả, đường dẫn `TONG-HOP.webm`, file WebAdmin đã đổi.
