# 37: Sửa README cũ + bán kính geofence không chồng nhau (Claude Code)

- **Worker:** Claude Code CLI, `claude-sonnet-5-5` (docs + đổi số liệu seed nhỏ, việc rõ ràng). Owner chốt 2026-12-03: "fix các lỗi agent tìm thấy".
- **Lỗi cần sửa (từ report task 33):**
  1. README mục 6 còn ghi "three sample POIs, vi + en" → đúng thực tế: 7 quán Vĩnh Khánh, 6 ngôn ngữ, 1 tour (đọc `WebAPI/Data/VinhKhanhSeeder.cs` để lấy số đúng).
  2. README mục 13 ghi landing page dùng TTS trình duyệt nhưng trang không đọc thành tiếng → sửa mô tả cho đúng (đọc `PublicPoiController.cs`/landing page).
  3. README có 2 sơ đồ kiến trúc (mục 3 bản cũ đơn giản + mục 10 bản mới) → giữ 1 (bản mới ở mục 3, mục 10 chỉ link `docs/diagrams.md`), không lặp.
  4. Rà README + `docs/PRD.md` tìm câu khác code (endpoint, role, tính năng) và sửa; đừng viết lại cả file.
  5. **Geofence chồng nhau:** 7 quán cách nhau ~55–100 m nhưng bán kính 40–50 m. Đặt bán kính seed = **25 m** cho cả 7 quán trong `VinhKhanhSeeder.cs` và trong dữ liệu mà `tools/update-real-db` dùng để cập nhật DB thật (nếu tool có dữ liệu riêng). Tính lại khoảng cách các cặp liền nhau (haversine) để chắc tổng 2 bán kính < khoảng cách; ghi bảng vào report. Cập nhật PRD/README nếu có nhắc bán kính.
- **Scope:** `README.md`, `docs/PRD.md`, `docs/diagrams.md` (chỉ nếu sai), `WebAPI/Data/VinhKhanhSeeder.cs` (chỉ số bán kính), `tools/update-real-db/**` (chỉ số bán kính), test seed nếu có test kiểm bán kính. KHÔNG chạy tool lên DB thật (lead làm sau, có backup). KHÔNG sửa `mobile-app/**`, controllers, `WebAdmin/**`.
- **Acceptance:** `dotnet build WebAPI/WebAPI.csproj` + `dotnet test tests/WebAPI.Tests` pass; link trong README không hỏng. Commit trên `claude/docs-fixes` (`docs: ...` / `fix(data): ...`), KHÔNG push. Cùng lỗi sau 2 lần → dừng, ghi "Cần hỗ trợ".
- **Report (tiếng Việt, cuối output):** files changed, bảng khoảng cách/bán kính, lệnh + kết quả.
