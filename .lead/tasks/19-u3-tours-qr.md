# U3: trang Tour + QR

- **Goal:** áp dụng DESIGN.md (hybrid A+C) cho các trang sau, dùng class dùng chung trong `WebAdmin/wwwroot/app.css` (.fg-card, .fg-btn, .fg-btn-primary, .fg-stamp, .fg-mono, skeleton/empty/error). Đọc `DESIGN.md`, `PRODUCT.md`.
- **Scope (chỉ các file này):** WebAdmin/Components/Pages/TourManagement.razor (+ .razor.css mới), QrManagement.razor (+ .razor.css mới)
- **Không đụng:** file css/layout chung, trang khác, WebAPI, MAUI. Giữ nguyên route, logic gọi API, chữ giao diện tiếng Việt. Không thêm package. Không chạy lệnh shell (lead tự build).
- **Việc:** Trang /tours: tour hiển thị dạng lộ trình (số thứ tự điểm dừng, đường nối, bản đồ nếu đã có), thẻ viền đậm. Trang /qr: lưới thẻ QR, nút tải, tem trạng thái. Mỗi trang đủ trạng thái loading (skeleton), empty, error ("Thử lại"). Responsive 375px và 1280px. Toạ độ/số liệu dùng font mono.
- **Acceptance:** lead chạy `dotnet build WebAdmin` 0 error.
- **Report:** 5 dòng cuối `.lead/reports/19-u3-tours-qr.md`: file đổi, điểm chưa làm.
