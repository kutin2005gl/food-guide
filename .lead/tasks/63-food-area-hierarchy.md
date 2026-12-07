# Task 63: food areas contain shops (khu ẩm thực → quán) + Điểm đến v2

Worker: Claude Code `claude-sonnet-5-5`. You are a WORKER: ignore the tech-lead role in CLAUDE.md.
Branch `claude/food-area` from `develop`, worktree `../wt-claude-food-area`.

## Goal
The project's unit is the **food area** (phố ẩm thực, chợ, chợ đêm, khu ẩm thực). A food area can contain **shops** (quán). Today all POIs are flat. For example, the 7 Vĩnh Khánh shops (Id 10–16, `Category` null) sit at the same level as their area "Phố ẩm thực Vĩnh Khánh" (Id 56).

The fix has two parts:
- Add a one-level parent link: an area has shops, and a shop has no children.
- Redesign the Điểm đến page to match the owner-approved mockup.

## Context (read first)
- `AGENTS.md`, `PRODUCT.md`.
- **Approved mockup**: `.lead/design/region-b/KhuQuan.dc.html`. It is HTML with inline styles; the data is in `renderVals()`. Translate it to Blazor + CSS isolation with the existing tokens. Do not copy inline styles.
- Task 60 report: `.lead/reports/60-region-browser-poi-page.md`. It explains how `RegionBrowser`, `RegionCatalog` and the query string (`?mien=&tinh=`) work. Reuse them. Do not rewrite them.
- Backend:
  - `WebAPI/Models/Entities/Poi.cs`.
  - `WebAPI/Data/AppDbContext.cs`.
  - `WebAPI/Migrations/` (latest is `20261206000000_AddPoiVerification`).
  - `WebAPI/Controllers/PoiController.cs`: Create, Update, Delete, `ToPoiDto`, and the nested `PoiDto`, `PoiCreateDto`, `PoiUpdateDto`.
  - `WebAPI/Data/VinhKhanhSeeder.cs`.
- Frontend: `WebAdmin/Components/Pages/Pois.razor` (+ `.razor.css`), `WebAdmin/Components/Shared/RegionBrowser*`, `WebAdmin/Services/RegionCatalog.cs`.

## Scope

### 1. Backend
- `Poi.ParentPoiId` (`int?`), with a self-reference FK and `OnDelete` Restrict. Add an EF migration (hand-written like the existing ones is fine, keep the naming style) and update the model snapshot.
- `PoiDto` gets these nullable fields:
  - `ParentPoiId` and `ParentName`.
  - `ChildCount` (number of active shops).
  - `TranslationCount` (distinct languages that have a Translation row).
  - All additive, so the MAUI app keeps working.
- `PoiCreateDto` and `PoiUpdateDto` get optional `ParentPoiId`, `Province`, `Category`, `Address`, `OpeningHours`.
- **Rules, enforced in the API, each with a test:**
  1. The parent must exist and be active, must itself have no parent (one level only), and must not be the POI itself. Otherwise return 400 with a Vietnamese message.
  2. A POI that has shops cannot get a parent (400).
  3. A shop's `Province` is always copied from its parent, on create and on update.
  4. Staff (`CanManagePoi`) may PUT their own POI, but `ParentPoiId`, `Province`, `Category`, `Address` and `OpeningHours` keep their stored values when Staff sends them. Only Admin changes these.
  5. Deleting an area that still has active shops returns 400: "Khu còn N quán, hãy chuyển hoặc xóa quán trước."
- `VinhKhanhSeeder`: if a POI named "Phố ẩm thực Vĩnh Khánh" exists, set it as the parent of the 7 seeded shops. Otherwise leave them without a parent. Never create that area.
  - The lead links the real DB after merge. Do **not** touch `WebAPI/FoodGuide.db`.

### 2. Điểm đến page v2 (route unchanged), as in KhuQuan
- Header buttons: "+ Thêm khu ẩm thực" (primary) and "+ Thêm quán". The shop form needs a "Thuộc khu" select, with areas of the current province first.
  - Area form: Tên, Loại (Phố ẩm thực / Chợ / Chợ đêm / Khu ẩm thực), Tỉnh/thành (the 34 from `RegionCatalog`), Địa chỉ, Mô tả, GPS, Bán kính.
  - Shop form: Tên, Thuộc khu, Địa chỉ, Mô tả, GPS, Bán kính. No province field: it comes from the area.
- Stat row: Khu ẩm thực · Quán · Chờ duyệt · Thiếu bản dịch.
  - "Thiếu bản dịch" counts POIs with `TranslationCount` < number of SupportedLanguages. Get the language count from the existing languages endpoint.
- Region tabs and province cards count **areas**. The card summary reads "N khu · M quán · K chờ duyệt".
- The list shows **areas only**:
  - A ▸/▾ toggle (a real button with `aria-expanded`) shows the area's shops indented below it, each with its own ⋯ menu.
  - Each row has a thumbnail (`ImageUrl`, or a neutral placeholder) and a "Bản dịch x / y" column with a small bar.
  - Chips: Tất cả / Đã duyệt / Chờ duyệt / category chips / "Khu có quán".
  - Paging (20 + "Xem thêm") counts areas.
- **Search** matches areas and shops. A matching shop shows under its area, with the area expanded.
- **Shops without a parent** (legacy data) appear as their own rows with a "Chưa gán khu" badge, so nothing is hidden.
- **Map**:
  - An area is a large pin with its radius circle. Its shops are small white dots, shown when the area is selected or the map is zoomed in.
  - The legend reads: Khu ẩm thực / Quán / Chờ duyệt.
- **Province info panel** under the map: number of areas by type, number of shops, how many have full translations, and the tour count from the existing tours endpoint.
- Staff view is unchanged: one POI, no region bar. Staff must not see the parent, province or category fields.
- Loading, empty and error states are in Vietnamese. Real buttons, keyboard works, WCAG AA. Phone layout stacks the map first.

## Out of scope
- MAUI app: it keeps its current geofence behaviour, where each POI has its own radius.
- Other admin pages, the import tool, the real DB, ports 5200/5210, ngrok.
- Do not commit or push.

## Acceptance
- `dotnet build FoodGuide.Tests.slnx`: 0 errors, no new warnings.
- `dotnet test FoodGuide.Tests.slnx --no-restore` passes, with the new tests for rules 1–5 and the seeder link.
- e2e passes everything; state the counts. The run command:
  `cd tests/e2e && CI=1 AzureTts__Key=dummy npm test -- --grep-invert '@readme|@demo' --reporter=line --output=node_modules/.cache/pw`
  - Update the existing specs.
  - Extend `regions.spec.ts`, or add a spec, for these flows:
    - Seed an area with 2 shops.
    - Expand the area and see the shops.
    - Search a shop name and see its area expanded.
    - Create a shop under an area through the UI.
  - Phone and laptop projects share one DB and run in parallel, so give every seeded name a unique per-attempt tag.
- Run the specs you touched 3 times: `--repeat-each 3 --retries 0`. All must pass.
- Screenshots go to `D:/DoAnTMAT/evidence/63/`, at 1440×900 and 390×844. Take them with a throwaway script, not a committed spec.
- If the same error happens twice, stop and write a "Cần hỗ trợ" section in the report.

## Report `.lead/reports/63-food-area-hierarchy.md` (in the worktree)
Summary · files changed · commands + results · screenshot paths · open issues · what tasks 61/62 must know.
