# 28 — README: cập nhật nội dung sau đợt redesign (Codex — agy hết quota tới ~12-09)

**Goal:** README.md mô tả đúng giao diện và tính năng hiện tại. Viết tiếng Anh, giọng văn giữ như README hiện có (ngắn, rõ, không quảng cáo).

**Context (đọc trước):** README.md, DESIGN.md, PRODUCT.md.

**Scope — chỉ được sửa `README.md`.** Không sửa file khác, không tạo ảnh.

**Việc cần làm:**
1. §2 Visitor app — thêm/cập nhật các ý (giữ các ý cũ còn đúng):
   - Map ở phần trên màn hình chính (khoảng 60% chiều cao), thẻ POI gần nhất bên dưới.
   - Khi đang thuyết minh: badge "Đang thuyết minh" và banner hiện tên POI kèm nút **Dừng** để dừng ngay; banner tự ẩn khi đọc xong.
2. §2 Admin dashboard — thêm 1 đoạn ngắn phía trên bảng: giao diện sáng (warm light theme, không có dark mode), responsive cho phone và laptop (sidebar trên laptop, bottom navigation trên phone), kiểm tra WCAG AA; trang đăng nhập không hiện menu. Trỏ tới [DESIGN.md](DESIGN.md) cho design tokens.
3. §11 Demo — thay câu "Screenshots are not yet included." bằng mục **Screenshots** dạng bảng 2 cột, dùng đúng 4 đường dẫn ảnh sau (lead sẽ thêm ảnh vào cùng nhánh):
   - `docs/images/screenshots/admin-pois-laptop.png` — "Admin: POI management (laptop)"
   - `docs/images/screenshots/admin-pois-phone.png` — "Admin: POI management (phone)"
   - `docs/images/screenshots/app-map.png` — "Visitor app: map and nearest POI"
   - `docs/images/screenshots/app-narrating.png` — "Visitor app: narration in progress"
   Giữ danh sách 4 bước "To try the main flow" bên dưới.
4. §13 — xoá ý "Add app screenshots." khỏi Suggested next steps. Các ý khác giữ nguyên.

**Out of scope:** §6 Running tests (lead tự cập nhật sau khi test e2e được merge), mọi file ngoài README.md, không bịa tính năng không có trong danh sách trên.

**Acceptance:** chỉ README.md thay đổi; Table of contents và các anchor vẫn đúng; không đổi các phần ngoài 4 mục trên.

**Report:** liệt kê các mục đã sửa (1–4) và mọi điểm còn nghi ngờ.
