# Task 50 — Staff account must be bound to a POI; hide Admin-only UI for Staff

## Goal
Owner decision (2026-12-04): a Staff account is ALWAYS assigned to one POI, and Staff never sees Admin-only parts of the dashboard.

## Context (read first)
- `WebAPI/Controllers/AuthController.cs` (user create/update), `WebAPI/Authentication/*` (roles, `CanManagePoi`, PoiEditors), `WebAPI/Models/Entities/AdminUser.cs`.
- WebAdmin: `Components/Pages/Users.razor`, `Home.razor` (Tổng quan: shortcuts), `Components/Layout/NavMenu.razor` (or equivalent), every page under `Components/Pages/`, `docs/prd/web.html` §4 sitemap/permissions.
- Tests: `tests/WebAPI.Tests/AuthorizationTests.cs`, e2e `tests/e2e/specs/*`.

## Scope
1. API: creating or updating a user with role Staff requires a valid existing active POI id (400 with Vietnamese message otherwise). Changing role Admin→Staff also requires it. xUnit tests.
2. Users.razor: POI dropdown required when role = Staff (client validation + show API error).
3. Staff UI: hide every Admin-only link/button/shortcut (nav menu, Tổng quan shortcuts and admin-only stat cards, action buttons on pages Staff can open). Pages Staff cannot use must redirect/show "Không có quyền" if opened by URL (check current behaviour; API already returns 403).
4. Staff on POI pages sees only their POI (verify; fix if not).
5. Playwright e2e: add a Staff flow (log in as staff → only allowed menu items visible, admin-only pages blocked, can edit own POI). The e2e runner (`tests/e2e/run.mjs`) seeds only an admin: create the staff user via API inside the test using the admin token.
6. Update `docs/prd/web.html` permission table + "Rủi ro và câu hỏi mở" (question answered) to match.

## Out of scope
Tour pages/TourManagement.razor, tour API, mobile app (another task edits them in parallel). Do not touch API 5200, dashboard 5210, ngrok, real DB. Do not commit.

## Acceptance
- WebAPI + WebAdmin build 0 errors; `dotnet test FoodGuide.Tests.slnx --no-restore` pass; e2e `cd tests/e2e && CI=1 AzureTts__Key=dummy npm test -- --grep-invert '@readme|@demo' --reporter=line --output=node_modules/.cache/pw` pass (node_modules is pre-installed; if it cannot run in your sandbox, say so).
- Screenshots of the Staff dashboard (laptop + phone) in `D:/DoAnTMAT/evidence/50/`.
- Report: summary, files, commands + results, open issues.
