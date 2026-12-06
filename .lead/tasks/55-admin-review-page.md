# Task 55 — WebAdmin page "Duyệt dữ liệu" for unverified food streets (wave D)

Worker: Claude Code `claude-sonnet-5-5` (effort high). You are a WORKER, ignore the tech-lead role in CLAUDE.md. Branch `claude/admin-review` from `develop` (after PR #71), worktree `../wt-claude-admin-review`.

## Goal
An Admin reviews the AI-collected food streets (imported as POIs with `IsVerified = false`) one by one: sees the data, the sources and the point on a map, can fix the position/radius, then approves or rejects. Nothing reaches visitors before approval.

## Context (read first)
- `DESIGN.md`, `PRODUCT.md` if present (UI rules: Vietnamese text, light theme only, WCAG AA, phone + laptop), `AGENTS.md`.
- API from task 54 (`WebAPI/Controllers/PoiController.cs`): `GET /api/Poi/review?province=&status=`, `POST /api/Poi/{id}/verify` (optional corrected lat/lng/radius in body — read the DTO), `POST /api/Poi/{id}/reject`. Admin only; Staff gets 403.
- WebAdmin: `Components/Pages/Pois.razor` (existing POI page with Leaflet map + how it calls the API with the JWT), `Components/Layout/NavMenu.razor` (Admin-only items pattern from task 50), e2e `tests/e2e/specs/*`, runner `tests/e2e/run.mjs`.

## Scope
1. New page `/duyet-du-lieu` ("Duyệt dữ liệu"), Admin only (nav item hidden for Staff; direct URL → "Không có quyền").
2. Filters: province, category, status (chưa duyệt / đã loại). Count per province.
3. Each item: name, category, province, address, opening hours, description, source links (open in new tab, `rel="noopener noreferrer"`), warnings if any, geocode status. Map (Leaflet, same tiles/attribution as Pois.razor) with the marker + radius circle; the admin can drag the marker and change the radius.
4. Actions: "Duyệt" (sends corrected lat/lng/radius if changed), "Loại", both with confirmation and a visible result; list updates without reload. Keyboard accessible.
5. Playwright e2e: seed 2 unverified POIs through the API/DB used by the runner, approve one (it then appears in the public POI API), reject the other, Staff cannot open the page. Add one `@readme`-free screenshot of the page (laptop + phone) to `D:/DoAnTMAT/evidence/55/`.

## Out of scope
API changes (if something is missing, write it under "Cần hỗ trợ" instead of changing the API), mobile app, import tool, real DB, ports 5200/5210, ngrok. Do not commit/push.

## Acceptance
- `dotnet build WebAdmin/WebAdmin.csproj` 0 errors, no new warnings; `dotnet test FoodGuide.Tests.slnx --no-restore` pass.
- e2e: `cd tests/e2e && CI=1 AzureTts__Key=dummy npm test -- --grep-invert '@readme|@demo' --reporter=line --output=node_modules/.cache/pw` all pass (state counts).
- Same error twice → stop, write "Cần hỗ trợ".

## Report `.lead/reports/55-admin-review-page.md` (in the worktree)
Summary · files · commands + results · screenshots path · open issues.
