# 46 — Thư mục PRD + PRD riêng cho phần web

## Goal
Owner muốn một thư mục `docs/prd/` có PRD riêng cho phần **web**: WebAdmin (Blazor) + trang công khai QR `/p/{poiId}` + các API mà web dùng. Viết bằng **tiếng Việt**, giữ thuật ngữ kỹ thuật tiếng Anh, cùng văn phong và cấu trúc với `docs/PRD.md` (đọc kỹ file này trước, nhất là mục 2, 4.2, 4.3, 6).

## Nội dung `docs/prd/web.md`
1. Tổng quan + mục tiêu của phần web, liên kết sang `../PRD.md` (PRD tổng) và `../diagrams.md`.
2. Người dùng: Admin, Staff (gán 1 POI), khách mở link QR.
3. Phạm vi: trong / ngoài phạm vi (đúng với code, ghi rõ "chưa làm").
4. Sơ đồ trang (sitemap) + bảng quyền: route, Admin, Staff.
5. Chức năng theo từng trang: user story + tiêu chí đạt kiểm được (số liệu lấy từ code, ghi file nguồn khi có hằng số).
6. User flow chính (Staff sửa nội dung + nghe thử + in QR; Admin tạo tour; Admin tạo tài khoản Staff; khách quét QR).
7. Phi chức năng: auth JWT, phân quyền ở API, responsive laptop/điện thoại, chỉ giao diện sáng, WCAG AA, tiếng Việt, xử lý lỗi/loading/empty.
8. Kiểm thử: Playwright e2e (đếm số test thật trong `tests/e2e`), test API; ghi lệnh chạy.
9. Rủi ro + câu hỏi mở.
Mọi điều viết ra phải kiểm được trong code (WebAdmin/, WebAPI/, tests/). Không bịa, không chắc thì ghi "chưa xác minh". Không ghi URL ngrok, key, mật khẩu, đường dẫn máy cá nhân.

## Thêm
- `docs/prd/README.md`: mục lục ngắn của thư mục (PRD tổng `../PRD.md`, PRD web `web.md`).
- Trong `docs/PRD.md`: thêm đúng 1 dòng vào bảng đầu file trỏ tới `prd/web.md`. Không sửa gì khác.

## Files allowed
`docs/prd/**`, 1 dòng trong `docs/PRD.md`.
## Acceptance
Mọi link nội bộ tồn tại. `git diff --check` sạch. Không commit.
## Report
Summary, files changed, những điểm đã kiểm bằng code, open issues.
