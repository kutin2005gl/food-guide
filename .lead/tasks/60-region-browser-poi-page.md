# Task 60: shared region browser + "Điểm đến" page redesign (style B)

Worker: Claude Code `claude-sonnet-5-5`. This is UI work plus a small additive API change. You are a WORKER: ignore the tech-lead role in CLAUDE.md.
Branch `claude/region-poi` from `develop`, worktree `../wt-claude-region-poi`.

## Goal
POIs now span 5 provinces (Hà Nội, Huế, Đà Nẵng with Hội An, TP.HCM, Cần Thơ), and more are coming. The admin must be able to browse by **region, then province**, search, and filter, instead of scrolling one long list.

The owner approved mockup "B". Build it as a **reusable region browser**: tasks 61 and 62 will reuse it on the Nội dung thuyết minh, Audio, Mã QR and Tour pages.

## Context (read first)
- `AGENTS.md`, `PRODUCT.md`, `DESIGN.md` if present.
- UI rules: Vietnamese text, routes unchanged, WCAG AA, phone + laptop, existing tokens in `WebAdmin/wwwroot/app.css` (`--fg-*`, 2px ink border, 3px offset shadow, Be Vietnam Pro).
- **Approved mockup**: `.lead/design/region-b/OptionB.dc.html` is the Điểm đến page. The other 4 files are for later tasks: read them only to keep the component reusable.
  - The files are HTML with inline styles. Data is in the `<script>` `renderVals()`.
  - Translate them into Blazor + CSS isolation using the existing tokens. Do not copy inline styles.
- `WebAdmin/Components/Pages/Pois.razor` (+ `.razor.css`): the current page. Keep every feature: add, edit, delete, image upload, Leaflet map, select POI, Staff restrictions.
- API:
  - `WebAPI/Controllers/PoiController.cs`: `GET /api/Poi` returns active POIs. Admin also sees unverified ones.
  - `GET /api/Poi/review?province=&status=` is Admin only.
  - `Shared/Models/PoiDto.cs`.
  - The `Poi` entity has `Province`, `Category`, `Address`, `OpeningHours`, `IsVerified`, `IsActive`.
- `WebAdmin/Components/Pages/DataReview.razor`: the existing admin page that already uses province, category and status.

## Scope
1. **API, additive only.** Add `Province`, `Category`, `Address`, `OpeningHours`, `IsVerified` to `PoiDto` and fill them in `ToPoiDto`.
   - Nullable, so old clients and the MAUI app keep working.
   - Add or extend a backend test that checks the fields come back.
   - No other API change. No migration.
2. **Region catalog** (WebAdmin, a small C# class).
   - Maps each province name in the DB to Miền Bắc, Miền Trung or Miền Nam. Cover all 34 province-level units after the 01/07/2025 merger (e.g. "Thành phố Hà Nội", "Thành phố Huế", "Thành phố Đà Nẵng", "Thành phố Hồ Chí Minh", "Thành phố Cần Thơ").
   - Matching is tolerant: trim, ignore a "Thành phố"/"Tỉnh" prefix, case-insensitive.
   - Short display names: "Hà Nội", "TP. Hồ Chí Minh", "Đà Nẵng · Hội An" (Hội An belongs to Đà Nẵng).
   - A POI with a null or unknown province goes to "Chưa rõ tỉnh". It is shown, never hidden.
   - Unit tests for the mapping.
3. **Reusable component** `RegionBrowser`, in `WebAdmin/Components/Shared/` or wherever shared components live.
   - Tabs: Toàn quốc / Miền Bắc / Miền Trung / Miền Nam, each with a count.
   - Province cards for the selected tab: name, total, a progress bar (green = first metric, orange = second metric, the rest grey), and a one-line summary.
   - The page decides what the metrics and the summary mean (on this page: đã duyệt / chờ duyệt). Parameters plus an `EventCallback` for the selected region and province.
   - Real `<button>`s with `role="tab"`/`aria-selected` and `aria-pressed`. Keyboard works. No emoji icons.
   - A province with 0 items is not shown. Remember the selection in the query string (`?mien=nam&tinh=...`) so a reload keeps it.
4. **Điểm đến page** (`Pois.razor`, route unchanged), as in OptionB:
   - Header: title "Điểm đến", search across the whole country (name, address, province), button "+ Thêm POI".
   - `RegionBrowser` on top. Below it, the Leaflet map and the list side by side. They stack on a phone, with the map first and a smaller height.
   - Map fits the selected province's POIs.
   - Pin colour by status, with a legend:
     - Đã duyệt = green.
     - Chờ duyệt = orange.
     - The colours must differ in lightness too, not only in hue.
   - List:
     - Filter chips: Tất cả / Đã duyệt / Chờ duyệt, plus category chips (Phố ẩm thực, Chợ, Chợ đêm, Khu ẩm thực).
     - Each row shows a status dot, the name, and "loại · địa chỉ".
     - Clicking a row selects the POI on the map.
     - The existing per-POI actions (edit, image, delete) sit in a "⋯"/more menu or the current details pattern.
     - Show 20 rows, then a "Xem thêm" button.
   - Rejected POIs are not on this page (they live in Duyệt dữ liệu). Do not add an "Đã loại" chip here.
   - Staff (one assigned POI) does not see the region bar. They keep today's simple view of their POI.
   - Loading, empty and error states in Vietnamese.

## Out of scope
- Other pages: tasks 61 and 62 do them. Ngôn ngữ is not redesigned at all.
- MAUI app, the import tool, the real DB `WebAPI/FoodGuide.db`, ports 5200/5210, ngrok.
- Do not commit or push. The lead commits.

## Acceptance
- `dotnet build FoodGuide.Tests.slnx`: 0 errors, no new warnings.
- `dotnet test FoodGuide.Tests.slnx --no-restore` passes.
- e2e: `cd tests/e2e && CI=1 AzureTts__Key=dummy npm test -- --grep-invert '@readme|@demo' --reporter=line --output=node_modules/.cache/pw` passes everything (state the counts).
  - Update the existing specs that touch the POI page.
  - Add one spec:
    - The region tab and province card filter the list.
    - Search finds a POI from another province.
    - Staff does not see the region bar.
  - The runner seeds data. Seed POIs in at least 2 provinces with the same approach as `review-seed.ts`.
- Screenshots of the page at 1440×900 and 390×844 go to `D:/DoAnTMAT/evidence/60/`.
- Same error twice: stop and write a "Cần hỗ trợ" section in the report.

## Report `.lead/reports/60-region-browser-poi-page.md` (in the worktree)
Summary · files changed · commands + results · screenshot paths · open issues. Note anything tasks 61/62 must know about using `RegionBrowser`.
