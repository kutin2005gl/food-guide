# Report: 16-u1-ui-foundation

- **File đổi:** `WebAdmin/Components/App.razor`, `WebAdmin/Components/Layout/NavMenu.razor`, `WebAdmin/Components/Layout/NavMenu.razor.css`, `WebAdmin/Components/Layout/MainLayout.razor.css`, `WebAdmin/wwwroot/app.css`.
- **Class dùng chung đã tạo:** `.fg-card`, `.fg-btn`, `.fg-btn-primary`, `.fg-stamp` (`.fg-stamp-ok`, `.fg-stamp-warn`, `.fg-stamp-danger`, `.fg-stamp-accent`), `.fg-mono`, `.fg-skeleton` (`.fg-skeleton-line`, `.fg-skeleton-card`), `.fg-empty`, `.fg-error`, `.bottom-nav` / `.bottom-nav-link`.
- **Token & Theme:** Giữ đầy đủ token light/dark trong `app.css`, bổ sung `--font-sans` (`"Be Vietnam Pro"` + fallback hệ thống) và `--font-mono`; `App.razor` đọc `localStorage('fg-theme')` và fallback theo `prefers-color-scheme` lần đầu trước khi tải CSS để tránh nháy màu.
- **Layout & Menu:** Sidebar cố định trên màn hình >= 641px, thanh điều hướng dưới (`.bottom-nav`) trên màn hình nhỏ (375px), nhãn menu tiếng Việt (`Tổng quan`, `Điểm đến`, `Tour`, `Mã QR`, `Thống kê`, `Giám sát`, `Tài khoản`) giữ nguyên `href`.
- **Điểm chưa làm:** `DESIGN.md` và `PRODUCT.md` không có trong worktree nên không thể đối chiếu bảng token gốc; chưa tự host file font `.woff2` cho `Be Vietnam Pro`; chưa chạy `dotnet build WebAdmin` theo ràng buộc không chạy lệnh shell.
