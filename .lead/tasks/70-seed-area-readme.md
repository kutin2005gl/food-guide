# Task 70: Seed the Vĩnh Khánh area and retake README shots

Worker: Claude Sonnet 5.5.

## Goal
On a fresh database the 7 Vĩnh Khánh shops have no parent area and no province, so every admin page (and the README screenshots from task 69) shows "Chưa rõ tỉnh", "0 khu", Miền Nam 0. Make a clean clone look like the real product, then retake the README screenshots.

## Context
- `WebAPI/Data/VinhKhanhSeeder.cs` (`SeedNewDatabase`, `StageUpsert`: it attaches shops only if the area already exists), `VinhKhanhContent.cs`, `WebAPI/Program.cs` (~line 91), `tools/update-real-db` (uses `StageUpsert`; must not change the real DB's existing area).
- Area/shop model: `Poi.ParentPoiId`, `Province`, `Category`, `IsVerified`; see `PoiController` and `.lead/reports/63-food-area-hierarchy.md`.
- `tests/e2e/specs/readme-shots.spec.ts`, `tests/e2e/README.md`, `.lead/reports/69-readme-admin-shots.md`.

## Scope
1. `SeedNewDatabase` (new DB only) also creates the area "Phố ẩm thực Vĩnh Khánh": Province "Thành phố Hồ Chí Minh", verified, active, centre of the 7 stops, a sensible radius, Category as used for areas, a short Vietnamese description and narration in the 6 languages (short, factual: street of seafood/snail stalls in Quận 4). The 7 shops get it as parent and its province. `StageUpsert` behaviour on an existing DB stays as is (no new area is created there).
2. Fix every unit/e2e test that counted the seeded POIs (e.g. `seededPoiCount`, "7 / 7 POI", region counts). Keep tests meaningful.
3. Retake README shots (`npm test -- --grep @readme`): pages should show Miền Nam / Thành phố Hồ Chí Minh, 1 khu · 7 quán. On Nội dung thuyết minh and Audio, select a shop so the detail pane is filled; on Điểm đến show the area list. Monitoring shot with an empty AzureTts key as in task 69. Open every PNG and check.
4. Update README captions if needed. Report `.lead/reports/70-seed-area-readme.md`.

## Out of scope
- No migrations, no change to the real DB or `tools/update-real-db` behaviour, no MAUI changes.

## Acceptance
- `dotnet build FoodGuide.Tests.slnx` 0 errors 0 warnings; `dotnet test FoodGuide.Tests.slnx` all pass (add a test: new DB has the area with 7 children and province).
- From `tests/e2e` with env `CI=1` and `AzureTts__Key=dummy`: `npm test -- --grep-invert @readme` all pass; `@readme` passes (ports 5841-5843 must be free; wait if busy, never kill processes). `npm ci` is done.
- Do not git commit.
