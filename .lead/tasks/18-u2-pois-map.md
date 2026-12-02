# U2: trang Điểm đến (POI) + bản đồ

- **Goal:** áp dụng DESIGN.md (hybrid A+C) cho các trang sau, dùng class dùng chung trong `WebAdmin/wwwroot/app.css` (.fg-card, .fg-btn, .fg-btn-primary, .fg-stamp, .fg-mono, skeleton/empty/error). Đọc `DESIGN.md`, `PRODUCT.md`.
- **Scope (chỉ các file này):** WebAdmin/Components/Pages/Pois.razor (+ Pois.razor.css mới), Translations.razor, AudioManagement.razor
- **Không đụng:** file css/layout chung, trang khác, WebAPI, MAUI. Giữ nguyên route, logic gọi API, chữ giao diện tiếng Việt. Không thêm package. Không chạy lệnh shell (lead tự build).
- **Việc:** Trang /pois: bản đồ Leaflet là vùng chính, danh sách thẻ POI bên cạnh (laptop) hoặc bottom sheet (phone); thẻ có ảnh, bán kính, toạ độ mono, tem trạng thái; form thêm/sửa theo style mới. Tương tự áp style cho /translations và /audio. Mỗi trang đủ trạng thái loading (skeleton), empty, error ("Thử lại"). Responsive 375px và 1280px. Toạ độ/số liệu dùng font mono.
- **Acceptance:** lead chạy `dotnet build WebAdmin` 0 error.
- **Report:** 5 dòng cuối `.lead/reports/18-u2-pois-map.md`: file đổi, điểm chưa làm.
