# Task 54 — Unverified POIs + food-street import tool (wave C)

Worker: Codex `gpt-6.2-sol`, effort high (migration + data import). Branch `codex/food-street-import` from `develop`, worktree `../wt-codex-food-street-import`.
Owner plan 2026-12-06: AI-collected data must never be visible to visitors before an admin verifies it. Wave D (admin review page) will build on the API you add here.

## Context (read first)
- `AGENTS.md`; `WebAPI/Models/Entities/Poi.cs`, `WebAPI/Data/*` (DbContext, seeding), `WebAPI/Controllers/PoiController.cs`, `PublicPoiController.cs`, `TourController.cs`, `AudioController` (or the controller serving `GET /api/Audio/{poiId}/{lang}`), analytics/QR endpoints that look up POIs, `WebAPI/Migrations/*`.
- Existing pattern for a DB tool with backup + dry-run: `tools/update-real-db/*`.
- Data format: brief `.lead/tasks/51-food-streets-pilot.md` (schema). Real files are git-ignored in the MAIN repo folder `D:/DoAnTMAT/feature_update/ThuyetMinhAmThuc/.lead/research/food-streets/{ha-noi,hue,can-tho,ho-chi-minh,da-nang}.json` (read-only for you; never copy them into git). Extra fields there: `geocode_status` (ok|approximate|not_found), `geocode_source`, `osm_ref`, `source_urls`, `warnings`, `type` (pho_am_thuc|khu_am_thuc|cho|cho_dem), `province`, `ward`, `ward_old`, `address`, `opening_hours`, `signature_dishes`.

## Scope
### Model + migration
1. `Poi` gets: `IsVerified` (bool; existing rows = true via migration default, new admin-created POIs = true), `Province` (string?), `Category` (string?), `Address` (string?), `OpeningHours` (string?), `SourceUrls` (string? JSON array), `DataSource` (string?, e.g. `ai-research-51`), `ExternalKey` (string?, unique when not null; used for idempotent import), `VerifiedAt` (DateTime?), `VerifiedBy` (string?). EF migration; must apply cleanly on a copy of an existing DB.
### Visibility (most important)
2. Unverified POIs are NEVER returned or usable by any visitor/guest endpoint: public POI list/detail, tour list/detail stops and distances, audio generation (`/api/Audio/...` must return 404 and must NOT call Azure for them), QR/deep-link lookups, analytics events targeting them (reject or ignore). Admin/Staff endpoints still see them.
3. Admin-only API for wave D: `GET /api/Poi/review?province=&status=` (unverified list with all new fields + `warnings` if you store them), `POST /api/Poi/{id}/verify` (sets IsVerified, VerifiedAt, VerifiedBy; optional corrected lat/lng/radius in body), `POST /api/Poi/{id}/reject` (IsActive=false, stays unverified). Staff → 403.
### Import tool
4. New console tool `tools/import-food-streets` (same style as update-real-db, + `.ps1` wrapper): `--db <path> --input <dir> [--apply]`. Default = dry-run: prints per file how many would be inserted / updated / skipped and why. `--apply`: first copies the DB to `<db>.backup-<yyyyMMdd-HHmmss>` (refuse to run if the copy fails), then upserts in one transaction.
   - Skip points with null lat/lng or `geocode_status = not_found` (report them).
   - `ExternalKey` = `<file-slug>:<normalized name>`; re-running never duplicates; never touches POIs without `DataSource` = the import's source; never deletes anything; never changes `IsVerified` of an already verified row.
   - Map: Name, Description = `description_vi` (+ "Món nổi bật: ..." from `signature_dishes`), Province, Category = type, Address, OpeningHours, SourceUrls, RadiusMeters by category (pho_am_thuc/khu_am_thuc 80, cho/cho_dem 60), IsVerified=false, IsActive=true, DataSource `ai-research-51`.
   - Do not create translations or audio (wave E costs money; owner decides later).
### Tests
5. xUnit: migration defaults (existing POIs verified), every visitor endpoint hides unverified POIs (list, detail, tour stops, tour distance from task 53 if present, audio 404 without calling the TTS provider, QR), review/verify/reject + Staff 403, import tool: dry-run writes nothing, apply creates backup, idempotent second run, skips not_found, does not touch other POIs. Use small fixture JSON under `tests/`.

## Out of scope
WebAdmin pages (wave D), app (MAUI), translations/audio generation, running the tool on the real DB (`WebAPI/FoodGuide.db` of the main folder — the lead does that). Do not touch API 5200, dashboard 5210, ngrok. Do not commit.

## Acceptance
- `dotnet build WebAPI/WebAPI.csproj` 0 errors 0 warnings; tool builds; `dotnet test FoodGuide.Tests.slnx --no-restore` all pass (state count; develop has 92+).
- Dry-run output of the tool against a COPY of a temp DB with the 5 real JSON files, pasted in the report (counts per city).
- If your sandbox blocks restore/build, say so under "Cần hỗ trợ" with the exact error; the lead will build.
- Same error twice after 2 attempts → stop, write "Cần hỗ trợ".

## Report (`.lead/reports/54-food-street-import.md`)
Summary · files changed · migration name · commands + results · dry-run output · open issues / Cần hỗ trợ.
