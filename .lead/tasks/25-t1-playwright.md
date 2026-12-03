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
