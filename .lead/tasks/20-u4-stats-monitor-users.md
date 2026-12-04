# U4: Tổng quan, Thống kê, Giám sát, Tài khoản, Đăng nhập

- **Goal:** áp dụng DESIGN.md (hybrid A+C) cho các trang sau, dùng class dùng chung trong `WebAdmin/wwwroot/app.css` (.fg-card, .fg-btn, .fg-btn-primary, .fg-stamp, .fg-mono, skeleton/empty/error). Đọc `DESIGN.md`, `PRODUCT.md`.
- **Scope (chỉ các file này):** Home.razor(+.css), Analytics.razor(+.css), Monitoring.razor(+.css), Users.razor, LanguageSettings.razor, Login.razor trong WebAdmin/Components/Pages/
- **Không đụng:** file css/layout chung, trang khác, WebAPI, MAUI. Giữ nguyên route, logic gọi API, chữ giao diện tiếng Việt. Không thêm package. Không chạy lệnh shell (lead tự build).
- **Việc:** Thẻ số liệu (số mono lớn), biểu đồ theo bảng màu token, tem LIVE ở /monitoring, bảng tài khoản, trang đăng nhập đúng hybrid. Mỗi trang đủ trạng thái loading (skeleton), empty, error ("Thử lại"). Responsive 375px và 1280px. Toạ độ/số liệu dùng font mono.
- **Acceptance:** lead chạy `dotnet build WebAdmin` 0 error.
- **Report:** 5 dòng cuối `.lead/reports/20-u4-stats-monitor-users.md`: file đổi, điểm chưa làm.
