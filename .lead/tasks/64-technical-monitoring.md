# Task 64: technical monitoring page (Giám sát v2)

Worker: Claude Code `claude-sonnet-5-5`. You are a WORKER: ignore the tech-lead role in CLAUDE.md.
Branch `claude/tech-monitoring` from `develop`, worktree `../wt-claude-tech-monitoring`.

## Goal
Turn "Giám sát" into a **technical** monitoring page, as in the owner-approved mockup. It answers one question: is the system healthy right now?

Visitor usage numbers move to the Thống kê page (another task). Remove them from this page.

## Context (read first)
- `AGENTS.md`, `PRODUCT.md`.
- **Approved mockup:** `.lead/design/region-b/GiamSat.dc.html`.
  - HTML with inline styles; the data is in `renderVals()`.
  - Translate it to Blazor + CSS isolation with the existing tokens. Do not copy inline styles.
- WebAPI:
  - `Program.cs`: the middleware order, `AddRateLimiter`, `RequestLimits`.
  - `Controllers/MonitoringController.cs`, `AuthController.cs` (Login).
  - `Services/AzureSpeechProvider.cs`, `TranslateService.cs`: how they get keys and endpoints.
  - The config keys `PublicBaseUrl` and `AzureTts__Key`.
- WebAdmin: `Components/Pages/Monitoring.razor` (+ `.razor.css`).

## Scope
**Another worker is changing `PoiController`, `Poi`, `AppDbContext`, the migrations and `Pois.razor` in parallel. Do not touch those files. No migration in this task.** Keep every new state in memory (singletons with bounded ring buffers): it resets on restart. Label that "từ lần khởi động" in the UI.

### 1. Backend (WebAPI). Every Admin-only endpoint goes under `/api/monitoring/...`
1. **Request metrics**
   - Middleware records method, route template (not the raw path with ids), status and elapsed ms for each `/api/*` request.
   - Keep 60 minutes in 2-minute buckets.
   - `GET /api/monitoring/performance` returns:
     - Totals: count, median, p95, 5xx rate.
     - Per-bucket p95.
     - Top 5 slowest endpoints by average.
2. **Service health** via `GET /api/monitoring/health`. Each check has a short timeout (≤ 3 s), runs in parallel, and is cached 30 s:
   - API: always ok, with process uptime.
   - Database: a trivial query with its ms, file size, and the latest applied migration name.
   - Azure Speech and Azure Translator:
     - Status is "not configured" when the key is missing.
     - Otherwise, a cheap authenticated call that does **not** spend synthesis or translation characters, for example the voices-list or languages endpoint.
     - Report ok or failed, with the ms.
   - Public link: ok when `PublicBaseUrl` is set and absolute; a warning when empty.
   - Map tiles: one HEAD or GET to the tile server the admin map uses, as ok/failed with the ms.
   - An overall state: ok, warning or error.
3. **Login security**
   - Record every login attempt: time, username, client IP, success or failure. No passwords, ever.
   - **Lockout:** after 5 consecutive failures for the same username, refuse that username for 15 minutes with 429 and a Vietnamese message. Success resets the count.
   - `GET /api/monitoring/logins` returns the 24 h counts and the last 20 attempts.
4. **Recent errors and warnings**
   - Capture unhandled exceptions and 5xx responses, plus warnings the app already logs: an `ILoggerProvider` that keeps Warning+ entries.
   - Group identical messages with a count.
   - `GET /api/monitoring/errors?level=` returns the last 50 groups.
   - Never include secrets, tokens or connection strings in messages.
5. **Server info** via `GET /api/monitoring/server`:
   - Version: git short sha if available at build, else the assembly informational version.
   - Environment, start time, working-set RAM.
   - Disk used by the uploads and audio folders.
   - Newest `FoodGuide.db.backup-*` timestamp next to the DB, if any.
6. Keep the old `summary` and `weekly` endpoints. The Thống kê task may reuse them.

### 2. Monitoring.razor, as in the mockup
- An overall status banner.
- 6 service cards.
- API performance: 4 KPIs, a latency bar chart with a dashed 500 ms threshold line, and the slowest endpoints.
- Login security panel.
- Server panel.
- Errors list with chips: Tất cả / Lỗi / Cảnh báo.
- **Behaviour:**
  - Auto-refresh every 30 s, with a "Kiểm tra lại ngay" button.
  - Show the last-check time.
  - Stop the timer on dispose.
- **States and accessibility:**
  - Loading, empty ("Chưa có lỗi nào từ lần khởi động") and error states, all in Vietnamese.
  - Status is never shown by colour alone: also an icon and a word.
  - WCAG AA. Phone layout stacks.

## Out of scope
- Other pages, MAUI, the real DB, ports 5200/5210, ngrok.
- No paid Azure calls.
- Do not commit or push.

## Acceptance
- `dotnet build FoodGuide.Tests.slnx`: 0 errors, no new warnings.
- `dotnet test FoodGuide.Tests.slnx --no-restore` passes. Add tests for:
  - Lockout: 5 failures, then 429; success resets the count.
  - Route-template grouping and p95 maths.
  - Health with Azure "not configured" when the keys are missing (no network in tests).
  - All new endpoints are Admin-only: Staff and anonymous get 401/403.
- e2e passes everything; state the counts. Run:
  `cd tests/e2e && CI=1 AzureTts__Key=dummy npm test -- --grep-invert '@readme|@demo' --reporter=line --output=node_modules/.cache/pw`
  - Update the existing monitoring spec.
  - Add checks: the banner, the service cards and the errors section render.
  - With the dummy key, Azure Speech shows failed or not-configured, never ok.
  - Mind that the lockout must not break other specs that log in with wrong passwords.
- Run the specs you touched with `--repeat-each 3 --retries 0`.
- **The e2e runner uses fixed ports 5841–5843, and another worker may be running e2e at the same time.**
  - Before every e2e run, check that the ports are free:
    `node -e "require('net').createServer().once('error',()=>{console.log('BUSY');process.exit(1)}).listen(5842,'127.0.0.1',function(){this.close();console.log('FREE')})"`
  - If the port is busy, wait about 2 minutes and check again.
  - Never kill other processes.
- Screenshots go to `D:/DoAnTMAT/evidence/64/`, at 1440×900 and 390×844. Take them with a throwaway script, not a committed spec.
- If the same error happens twice, stop and write a "Cần hỗ trợ" section in the report.

## Report `.lead/reports/64-technical-monitoring.md` (in the worktree)
Summary · files changed · commands + results · screenshot paths · open issues.
