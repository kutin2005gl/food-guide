# 28b: README — 2 ảnh WebAdmin trang Điểm đến (Claude Code)

- **Worker:** Claude Code CLI, model `claude-opus-5-5` (owner cho phép dùng Opus 2026-12-03), lý do: task đầu tiên của worker mới, cần chụp ảnh đẹp + sửa README cẩn thận.
- **Goal:** tạo 2 ảnh PNG cho khung ảnh README (dòng ~332-333):
  - `docs/images/screenshots/admin-pois-laptop.png` — viewport 1280x800, KHÔNG full-page.
  - `docs/images/screenshots/admin-pois-phone.png` — viewport 375x812, KHÔNG full-page.
  Ảnh phải thấy rõ bản đồ có marker các quán Vĩnh Khánh + danh sách POI, theme sáng, không có dialog/lỗi.
- **Context:** `tests/e2e/README.md` (runner `npm test` tự dựng API 5841 + WebAdmin 5842 + proxy 5843 với DB tạm, tile OSM được thay ảnh giả), `tests/e2e/specs/pages.spec.ts`, `tests/e2e/specs/fixtures.ts`, `README.md`.
- **Cách làm đề xuất:** thêm spec `tests/e2e/specs/readme-shots.spec.ts` tag `@readme`, đăng nhập như các spec khác, mở trang Điểm đến, chờ marker hiện, chụp `page.screenshot()` (viewport) thẳng vào `docs/images/screenshots/` theo tên project (laptop/phone). Chạy: `cd tests/e2e && npm test -- --grep @readme`. Nếu cổng 5841-5843 đang bận (Codex đang chạy A2 trên máy, có thể dùng 58xx), chờ vài phút rồi thử lại; KHÔNG tắt process không phải của bạn.
- **Scope (chỉ được sửa/tạo):** `tests/e2e/specs/readme-shots.spec.ts`, `docs/images/screenshots/admin-pois-*.png`, `README.md` (chỉ phần ảnh nếu cần chỉnh chú thích; 2 ảnh app `app-map.png`, `app-narrating.png` sẽ thêm sau từ A2 — giữ nguyên dòng tham chiếu).
- **Out of scope:** code WebAdmin/WebAPI/MAUI, các spec khác, `.lead/STATUS.md`.
- **Acceptance:** 2 ảnh tồn tại, đúng kích thước 1280x800 và 375x812 (hoặc x2 nếu deviceScaleFactor 2), bạn đã tự mở xem ảnh; `npm test -- --grep @readme` pass; `npm test` toàn bộ vẫn pass (spec mới không làm hỏng spec cũ). Commit trên nhánh hiện tại (`docs: ...` hoặc `test(e2e): ...`), KHÔNG push.
- **Report:** in ra cuối: files changed, lệnh đã chạy + kết quả, kích thước ảnh, vấn đề còn mở.
