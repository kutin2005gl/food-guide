# Report: 19-u3-tours-qr
- Đã áp dụng DESIGN.md (hybrid A+C) cho `/tours` (lộ trình điểm dừng có số thứ tự và đường nối, `.fg-card`, `.fg-btn`, `.fg-stamp`, `.fg-mono`) và `/qr` (lưới thẻ QR, nút tải, tem trạng thái, tọa độ mono).
- Đã bổ sung đầy đủ trạng thái loading (`.fg-skeleton`), empty (`.fg-empty`), error (`.fg-error` + nút "Thử lại") và responsive 375px / 1280px cho cả hai trang.
- File đổi: `WebAdmin/Components/Pages/TourManagement.razor`, `WebAdmin/Components/Pages/TourManagement.razor.css` (mới), `WebAdmin/Components/Pages/QrManagement.razor`, `WebAdmin/Components/Pages/QrManagement.razor.css` (mới).
- Điểm chưa làm: chưa chạy `dotnet build WebAdmin` (do ràng buộc không chạy lệnh shell; lead tự build kiểm tra); trang `/tours` không thêm bản đồ Leaflet vì dữ liệu `PoiDto` hiện tại trên trang chưa có tọa độ.
