# U1: nền tảng giao diện WebAdmin (agy)

- **Goal:** áp dụng DESIGN.md (hybrid A+C) cho khung chung của WebAdmin.
- **Context:** `DESIGN.md`, `PRODUCT.md`, `WebAdmin/` (wwwroot css, MainLayout, NavMenu, App.razor).
- **Scope:** chỉ `WebAdmin/wwwroot/**` (css, font tự host nếu cần), `WebAdmin/Components/Layout/**`, `App.razor`. KHÔNG sửa các trang trong `Pages/`, KHÔNG sửa route, WebAPI, MAUI.
- **Việc:**
  1. Design tokens CSS (light + dark) đúng bảng trong DESIGN.md; font Be Vietnam Pro + mono, có fallback hệ thống, không phụ thuộc CDN.
  2. Layout: sidebar (laptop) / thanh điều hướng dưới (phone); menu tiếng Việt: Tổng quan, Điểm đến, Tour, Mã QR, Thống kê, Giám sát, Tài khoản (giữ nguyên href hiện có).
  3. Toggle sáng/tối (lưu localStorage, theo prefers-color-scheme lần đầu), không nháy khi tải.
  4. Lớp CSS dùng chung: `.fg-card`, `.fg-btn`, `.fg-btn-primary`, `.fg-stamp`, `.fg-mono`, skeleton loading, empty, error; focus ring; reduced-motion.
- **Ràng buộc:** không chạy lệnh shell, lead tự build. Chữ giao diện tiếng Việt. Không thêm package.
- **Acceptance:** lead chạy `dotnet build WebAdmin` 0 error; trang chạy được ở 375px và 1280px.
- **Report:** 5 dòng cuối `.lead/reports/16-u1-ui-foundation.md`: file đổi, class dùng chung đã tạo, điểm chưa làm.

## Vòng 2 (bắt buộc)
Vòng 1 chưa đọc được DESIGN.md. Giờ `DESIGN.md` đã ở gốc repo. Đọc nó và sửa `WebAdmin/wwwroot/app.css` + layout để dùng ĐÚNG token `--fg-*` (light + dark), font Be Vietnam Pro/JetBrains Mono, viền 2px + shadow cứng cho `.fg-card`, tem `.fg-stamp`, nút `.fg-btn`/`.fg-btn-primary`, focus ring accent. Thay các màu/biến cũ không theo bảng. Không chạy lệnh shell.
