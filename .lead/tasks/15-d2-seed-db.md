# D2: seed POI thật + bản dịch + script cập nhật DB thật (Codex)

- **Goal:** thay dữ liệu demo bằng POI thật từ `.lead/research/poi-data.md` (D1).
- **Context:** `.lead/research/poi-data.md`, seeder trong `WebAPI/` (tìm `Seed`), entity Poi/Translation/Tour/Language, `AGENTS.md`.
- **Scope:** seeder WebAPI, `tools/update-real-db/` (script), `tests/WebAPI.Tests/`. Không đụng WebAdmin/MAUI.
- **Việc:**
  1. Seed (DB mới) 6–8 POI thật + tour; mỗi POI có bản dịch đủ 6 ngôn ngữ đang có (vi gốc từ D1; en/zh/ja/ko/... dịch tự nhiên, 60–90 từ).
  2. Script idempotent `tools/update-real-db/` cập nhật DB thật (`D:\DoAnTMAT\run\...`/`WebAPI/FoodGuide.db` theo STATUS): TỰ BACKUP file DB (copy kèm timestamp) trước, KHÔNG xoá dữ liệu cũ (POI cũ → đặt không active hoặc giữ nguyên), upsert theo tên. Có `--dry-run`, mặc định dry-run. KHÔNG chạy lên DB thật; chỉ chạy trên bản copy trong test.
  3. Test: toạ độ trong Q4, radius 30–80, đủ ngôn ngữ, script chạy 2 lần không nhân đôi.
- **Out of scope:** ảnh, UI, TTS, API 5200/5210 (không tắt).
- **Acceptance:** `dotnet build` 0 warning mới; `dotnet test tests/WebAPI.Tests` pass.
- **Report:** `.lead/reports/15-d2-seed-db.md`: file đổi, lệnh + kết quả, cách lead chạy script thật.
