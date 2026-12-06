# Task 65: Thống kê v2 (visitor usage by province and area)

Worker: Claude Code `claude-sonnet-5-5`. You are a WORKER: ignore the tech-lead role in CLAUDE.md.
Branch `claude/analytics-area` from `develop`, worktree `../wt-claude-analytics-area`.

## Goal
Redesign "Thống kê" so it shows how **visitors** use the guide, as in the owner-approved mockup:
- which provinces and food areas they listen to;
- what time of day they listen;
- which areas nobody has listened to yet, and why.

Technical health stays on the Giám sát page (task 64, running in parallel).

## Context (read first)
- `AGENTS.md`, `PRODUCT.md`.
- **Approved mockup:** `.lead/design/region-b/ThongKe.dc.html`.
  - HTML with inline styles; the data is in `renderVals()`.
  - Translate it to Blazor + CSS isolation with the existing tokens. Do not copy inline styles.
- Data model (task 63, report `.lead/reports/63-food-area-hierarchy.md`):
  - `Poi.ParentPoiId`: an area has shops, one level only.
  - An area is a POI with no parent.
  - **Listens on a shop roll up into its area.**
- Backend:
  - `WebAPI/Controllers/AnalyticsController.cs`: the existing `summary`, `trend`, `top-pois` and `events` endpoints.
  - `AnalyticsEvent`: EventType listen / enter_poi / exit_poi, PoiId, DurationSeconds, CreatedAt.
  - `UsageController`.
- Frontend:
  - `WebAdmin/Components/Pages/Analytics.razor` (+ `.razor.css`).
  - `WebAdmin/Components/Shared/RegionBrowser*` and `WebAdmin/Services/RegionCatalog.cs` for the region tabs. Reuse them.

## Scope
**Task 64 is changing `MonitoringController`, `AuthController`, `Program.cs` middleware and `Monitoring.razor` in parallel. Do not touch those files. Do not touch `PoiController`, the entities, `AppDbContext` or the migrations either. No migration.**

### 1. Backend: new Admin-only endpoints under `/api/analytics/` (keep all old endpoints)
1. `range` query parameter: `7d`, `30d` or `all`, defaulting to `30d`. All times are in Vietnam time (UTC+7), for hours and days.
2. `GET overview?range=` returns:
   - KPIs: listens, distinct devices (SessionId), average listen seconds, areas with at least one listen.
   - Each KPI also carries a delta against the previous period of the same length. `all` has no delta.
3. `GET by-province?range=` returns listens per province, with area and shop counts. Include provinces that have areas but 0 listens.
4. `GET by-area?range=&province=` returns, per area:
   - its listens, including those of its shops;
   - its top shop;
   - its average listen seconds.
   Sort by listens, descending.
5. `GET by-hour?range=&province=` returns 24 buckets of listens, plus the peak window, e.g. "18h–21h".
6. `GET unheard?range=&province=` returns areas with 0 listens, each with a reason:
   - "Chưa duyệt" (not verified);
   - "Thiếu bản dịch" (fewer translations than SupportedLanguages);
   - "Thiếu audio" (no audio for at least one language);
   - otherwise "Chưa có khách ghé".
   An area can have more than one reason.
7. Use efficient queries: group in SQL where EF can translate it; no N+1.
8. Tests (`tests/WebAPI.Tests`) cover:
   - the shop→area roll-up;
   - the range filter and the delta;
   - hour bucketing in UTC+7;
   - the unheard reasons;
   - Admin-only access (Staff and anonymous get 401/403).

### 2. Analytics.razor, as in the mockup
- Range switch: 7 ngày / 30 ngày / Tất cả.
- KPI row with deltas. Each delta shows an arrow and a word, not colour alone.
- Region tabs.
- "Lượt nghe theo tỉnh": clicking a province filters the page to it. Keep it in the query string `?tinh=`, like the task 60 pages.
- "Khu ẩm thực được nghe nhiều".
- "Giờ khách nghe nhiều": a bar chart with the peak window marked.
- "Khu chưa ai nghe", with reasons.
- Remove technical health content from this page, if any is still there.
- Loading, empty ("Chưa có lượt nghe nào trong khoảng này") and error states, all in Vietnamese.
- Real buttons, keyboard support, WCAG AA. Phone layout stacks. Charts get a text alternative (aria-label or a hidden table).

## Out of scope
- Other pages, MAUI, the real DB, ports 5200/5210, ngrok, Azure.
- Do not commit or push.

## Acceptance
- `dotnet build FoodGuide.Tests.slnx`: 0 errors, no new warnings.
- `dotnet test FoodGuide.Tests.slnx --no-restore` passes, with the new tests.
- e2e passes everything; state the counts. Run:
  `cd tests/e2e && CI=1 AzureTts__Key=dummy npm test -- --grep-invert '@readme|@demo' --reporter=line --output=node_modules/.cache/pw`
  - Update the existing analytics spec.
  - Add a flow:
    1. Seed an area with 2 shops and listen events on a shop.
    2. The area appears in "được nghe nhiều".
    3. A second seeded area with no events appears in "chưa ai nghe".
    4. The range switch works.
  - Phone and laptop projects share one DB and run in parallel, so tag every seeded name per attempt.
- Run the specs you touched with `--repeat-each 3 --retries 0`.
- **The e2e runner uses fixed ports 5841–5843, and other workers may run e2e at the same time.**
  - Before every e2e run, check that the port is free:
    `node -e "require('net').createServer().once('error',()=>{console.log('BUSY');process.exit(1)}).listen(5842,'127.0.0.1',function(){this.close();console.log('FREE')})"`
  - If it is busy, wait about 2 minutes and check again.
  - Never kill other processes.
- Screenshots go to `D:/DoAnTMAT/evidence/65/`, at 1440×900 and 390×844. Take them with a throwaway script.
- If the same error happens twice, stop and write a "Cần hỗ trợ" section in the report.

## Report `.lead/reports/65-analytics-by-area.md` (in the worktree)
Summary · files changed · commands + results · screenshot paths · open issues.
