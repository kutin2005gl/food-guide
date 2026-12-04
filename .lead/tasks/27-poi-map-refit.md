# 27 — Sửa bản đồ POI trống trên laptop (lead)

**Goal:** Sau khi lưu POI hoặc bấm "Thử lại", bản đồ Leaflet ở trang POI (laptop) phải hiện lại đủ marker.

**Nguyên nhân:** Blazor tạo lại div `#poi-leaflet-map` sau skeleton/lỗi → `fgPoiMap.render` dựng map mới ở tâm mặc định, nhưng `lastFitKey` vẫn là giá trị cũ nên bỏ qua `fitBounds`; ngoài ra `fitBounds` chạy trước `invalidateSize` (khung có thể 0px).

**Scope:** chỉ `WebAdmin/Components/Pages/Pois.razor` (đoạn JS `fgPoiMap`).
- Reset `lastFitKey` khi dựng map mới.
- Gọi `invalidateSize()` rồi mới `fitBounds`/`panTo`, lặp lại sau 60 ms; bỏ qua nếu map đã bị thay.

**Acceptance:** `dotnet build`, `dotnet test` xanh; test Playwright `checkRestoredPoiMap` (task 25, vòng 2) pass trên laptop + phone.
**Model:** lead (Claude Opus 5.5), không giao worker vì sửa nhỏ, liên quan tới test đang viết ở task 25.
