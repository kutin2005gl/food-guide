# Task 66: Tài khoản theo khu (Staff scope = whole area or one shop)

Worker: Claude Code `claude-sonnet-5-5`. You are a WORKER: ignore the tech-lead role in CLAUDE.md.
Branch `claude/accounts-area` from `develop`, worktree `../wt-claude-accounts-area`.

## Goal
The admin manages accounts **by food area**, as in the owner-approved mockup. A Staff account is responsible for one of two scopes:
- **Cả khu**: the area and all its shops;
- **Một quán**: one shop only.

An area can have several Staff.

## Design decision (lead): no migration
- Keep `AdminUser.PoiId` as the single scope.
  - If it points to an **area** (a POI with no parent), the scope is "Cả khu".
  - If it points to a **shop** (a POI with `ParentPoiId`), the scope is "Một quán".
- Several Staff may hold the same `PoiId`.
- The permission check must cascade: a Staff whose `PoiId` is area A may manage A and every POI whose `ParentPoiId == A`.

## Context (read first)
- `AGENTS.md`, `PRODUCT.md`.
- **Approved mockup:** `.lead/design/region-b/TaiKhoan.dc.html`.
  - HTML with inline styles; the data is in `renderVals()`.
  - Translate it to Blazor + CSS isolation with the existing tokens. Do not copy inline styles.
- Task 63 report `.lead/reports/63-food-area-hierarchy.md`: the area→shop model and the Staff rules in `PoiController`.
- `WebAPI/Authentication/DashboardAuthentication.cs`: `CanManagePoi` is claim-only today. Its callers are:
  - `PoiController` (lines ~200 and ~276);
  - `TranslationController`;
  - `TtsController`;
  - `AudioQueueController`.
- `AuthController` `register` and `users`. `AdminUser` has Username, FullName, Role, PoiId, IsActive and CreatedAt.
- WebAdmin:
  - `Components/Pages/Users.razor` (+ `.razor.css`).
  - The Staff view in `Pois.razor`, which today shows one POI.
  - `RegionBrowser*` and `RegionCatalog`.

## Scope
**Task 64 is editing `AuthController.Login`, `Program.cs` middleware and `MonitoringController` in parallel. Task 65 is editing `AnalyticsController` and `Analytics.razor`. Do not touch those parts.**
- Put the new account endpoints in a **new controller**.
- Make only minimal changes to `AuthController`: none to Login.
- No migration, and no change to `AdminUser` or `AppDbContext`.

### 1. Backend
1. Replace the claim-only check with an injectable `IPoiAccess`, method `CanManageAsync(ClaimsPrincipal, int poiId)`:
   - Admin may manage everything.
   - Staff may manage `poiId == scope`, or `poi.ParentPoiId == scope`.
   - Use it in every caller listed above.
   - Keep the task 63 Staff rule: Staff cannot change ParentPoiId, Province, Category, Address or OpeningHours.
2. Staff `GET` of POIs returns their scope: the area plus its shops, or the single shop. Check how the Staff list is served today, and keep the MAUI and public endpoints unchanged.
3. New Admin-only endpoints, for example `/api/accounts/...`:
   - list areas, each with its Staff (scope Cả khu / Một quán, and the shop name for Một quán);
   - list people, each with their scope;
   - assign an existing Staff to an area or a shop;
   - remove an assignment (`PoiId = null`);
   - create a Staff already assigned to a scope;
   - activate and deactivate an account.
4. Validation:
   - the scope POI must exist and be active;
   - an Admin cannot be assigned;
   - you cannot deactivate yourself or the last active Admin.
   Errors are 400 with Vietnamese messages.
5. Never return PasswordHash.
6. Tests cover:
   - the cascade: a Staff on area A may edit shop A1 but not shop B1;
   - shop scope: no access to the sibling shop or the area;
   - the assignment and create endpoints;
   - the validation rules;
   - Admin-only access (Staff and anonymous get 401/403).

### 2. Users.razor, as in the mockup
- "Theo khu" / "Theo người" toggle, kept in the query string.
- **Theo khu:**
  - region tabs, then a list of areas, each with its Staff count;
  - the selected area panel shows its Staff, each with a scope badge "Cả khu" or "Một quán · <tên quán>";
  - "Giao phụ trách" picks an existing Staff ("Chọn Staff…") and a scope (Cả khu, or Một quán with a shop select);
  - "Tạo tài khoản Staff mới cho khu này" creates a Staff with the same scope choice;
  - "Chưa có ai phụ trách." is the empty state.
- **Theo người:** a table of accounts with role, scope, active state and actions.
- **Staff view in Pois.razor:** a Staff with "Cả khu" scope sees their area with its shops, using the task 63 list style, and no region bar. A shop-scope Staff sees one POI, as today.
- Loading, empty and error states in Vietnamese. Real buttons, keyboard, WCAG AA. Phone layout stacks.

## Out of scope
- Other pages, MAUI, the real DB, ports 5200/5210, ngrok, Azure.
- Do not commit or push.
- Never write real passwords in code, tests or the report. Use test-only values.

## Acceptance
- `dotnet build FoodGuide.Tests.slnx`: 0 errors, no new warnings.
- `dotnet test FoodGuide.Tests.slnx --no-restore` passes, with the new tests.
- e2e passes everything; state the counts. Run:
  `cd tests/e2e && CI=1 AzureTts__Key=dummy npm test -- --grep-invert '@readme|@demo' --reporter=line --output=node_modules/.cache/pw`
  - Update `staff.spec.ts` and the users spec.
  - Add a flow:
    1. Seed an area with 2 shops.
    2. Create a Staff with scope Cả khu from the UI.
    3. Log in as that Staff and see the area and both shops.
    4. Edit a shop description and save.
    5. A shop-scope Staff sees only their shop.
  - Tag every seeded name per attempt.
  - Task 64 adds a login lockout (5 failures, then 429). Use unique usernames, so this never trips it.
- Run the specs you touched with `--repeat-each 3 --retries 0`.
- **The e2e runner uses fixed ports 5841–5843, and other workers may run e2e at the same time.**
  - Before every e2e run, check that the port is free:
    `node -e "require('net').createServer().once('error',()=>{console.log('BUSY');process.exit(1)}).listen(5842,'127.0.0.1',function(){this.close();console.log('FREE')})"`
  - If it is busy, wait about 2 minutes and check again.
  - Never kill other processes.
- Screenshots go to `D:/DoAnTMAT/evidence/66/`, at 1440×900 and 390×844. Take them with a throwaway script.
- If the same error happens twice, stop and write a "Cần hỗ trợ" section in the report.

## Report `.lead/reports/66-accounts-by-area.md` (in the worktree)
Summary · files changed · commands + results · screenshot paths · open issues · what tasks 61/62 must know.
