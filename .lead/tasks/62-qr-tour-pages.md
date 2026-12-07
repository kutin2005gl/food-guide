# Task 62: Mã QR + Tour pages v2, with a same-province rule for tours

Worker: Claude Code `claude-sonnet-5-5`. You are a WORKER: ignore the tech-lead role in CLAUDE.md.
Branch `claude/qr-tour` from `develop`, worktree `../wt-claude-qr-tour`.

## Goal
Redesign the Mã QR page (`QrManagement.razor`) and the Tour page (`TourManagement.razor`) to match the owner-approved mockups.

The owner decided that **a tour only contains stops from one province**. Enforce this in the API, not only in the UI.

## Context (read first)
- `AGENTS.md`, `PRODUCT.md`.
- Approved mockups: `.lead/design/region-b/MaQR.dc.html` and `.lead/design/region-b/Tour.dc.html`.
  - HTML with inline styles; the data is in `renderVals()`.
  - Translate them to Blazor + CSS isolation with the existing tokens.
- Reports `.lead/reports/60-*.md`, `63-*.md` and `66-*.md`, which cover:
  - `RegionBrowser` and `RegionCatalog`, with `?mien=&tinh=`;
  - the area → shop model (`ParentPoiId`);
  - Staff scope, where `GET /api/poi` already returns the scope.
- `QrController`, `TourController`, and their DTOs and entities. Check how the MAUI app reads tours, so that its contract is unchanged.

## Scope
Files you may change:
- `QrManagement.razor` and `TourManagement.razor`, with their `.razor.css` files.
- `TourController`, and the tour DTOs when the change is additive.
- `QrController`, only if needed and additive.
- New shared components, plus tests and e2e specs.
- Do not touch `Translations.razor` or `AudioManagement.razor`: another task changes them in parallel. Do not touch Pois.razor or Users.razor either. No migration.

### Backend: tour province rule
- On create and update, every stop must be an active POI, and all stops must share one `Province`, using a normalised comparison.
  - If they do not, return 400 with a Vietnamese message naming the provinces found, for example "Tour chỉ gồm điểm trong cùng một tỉnh/thành. Đang có: TP. Hồ Chí Minh, Đà Nẵng."
  - Stops that are shops use their area's province. After task 63 a shop's Province is already copied from its area.
- Existing tours that break the rule must keep loading and must not break the MAUI app. The rule applies only when a tour is saved.
- Add tests for:
  - a mixed-province tour, which is rejected;
  - a same-province tour, which is accepted;
  - an inactive stop, which is rejected;
  - an existing mixed tour, which still lists.

### Mã QR (MaQR mockup)
- Region tabs and a province view, grouped as area ▸ shops, with "Tìm khắp cả nước".
- Each POI has a QR preview with "Tải PNG" and "Sao chép link".
- Multi-select with "Chọn tất cả N mã của <tỉnh>", then "In N mã đã chọn". The print layout has one card per code, with the POI name under the QR.
- Keep the existing QR content and URL format: the MAUI app scans it.

### Tour (Tour mockup)
- Region tabs. The tour list is filtered by province, and "+ Tạo tour" creates the tour in the current province.
- The editor shows:
  - The ordered stops ("N điểm dừng · theo thứ tự đi"), which can be reordered with buttons. Keyboard users must be able to reorder; drag is optional.
  - "+ Thêm điểm (chỉ ở <tỉnh>)", which offers only POIs of that province, grouped as area ▸ shops.
  - A walking-length estimate ("khoảng [độ dài] đi bộ"), computed with the haversine formula between consecutive stops.
  - An "Đang hiện trên app" state.
  - "Dịch lại tự động khi lưu tour", if the existing flow already does this. Otherwise show it as info only.
  - "Lưu tour", which shows the API's 400 message inline.
- Staff: drop any client-side `Session.PoiId` filter, as on the other pages.
- Loading, empty and error states in Vietnamese. Real buttons, keyboard support, WCAG AA. Phone layout stacks.

## Out of scope
- MAUI code, the real DB, ports 5200/5210, ngrok, Azure.
- Do not commit or push.

## Acceptance
- `dotnet build FoodGuide.Tests.slnx`: 0 errors, no new warnings.
- `dotnet test FoodGuide.Tests.slnx --no-restore` passes, with the new tests.
- e2e passes everything; state the counts.
  - Run:
    `cd tests/e2e && CI=1 AzureTts__Key=dummy npm test -- --grep-invert '@readme|@demo' --reporter=line --output=node_modules/.cache/pw`
    If your shell refuses inline env vars, use a small wrapper script. Run `npm ci` first if `node_modules` is missing.
  - Update the existing specs.
  - Add flows:
    1. Create a tour in one province with 3 stops, reorder them, and save.
    2. Adding a stop from another province is impossible in the UI.
    3. A mixed-province request through the API gets 400.
    4. Select 2 QR codes and see the print view with 2 cards.
  - Tag every seeded name per attempt.
- Run the specs you touched with `--repeat-each 3 --retries 0`.
- **The e2e runner uses fixed ports 5841–5843, and another worker may run e2e at the same time.**
  - Before every run, check that all three ports are free.
  - If one is busy, wait about 2 minutes and check again.
  - Never kill other processes.
- Screenshots go to `D:/DoAnTMAT/evidence/62/`, at 1440×900 and 390×844, taken with a throwaway script.
- If the same error happens twice, stop and write a "Cần hỗ trợ" section in the report.

## Report `.lead/reports/62-qr-tour-pages.md` (in the worktree)
Summary · files changed · commands + results · screenshot paths · open issues.
