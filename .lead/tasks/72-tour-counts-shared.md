# Task 72: Tour page counts tours + province catalog moves to Shared (Claude Sonnet 5.5)

## Goal
1. On the admin Tour page (`/tour`, `WebAdmin/Components/Pages/TourManagement.razor`), the numbers on the region tabs (Toàn quốc / Miền Bắc / Trung / Nam) and on each province card must count **tours**, not approved points. The card summary line may still mention points (e.g. "2 tour · 15 điểm đã duyệt"), but the big number/badge = tours. A province with 0 tours still shows (so an admin can create the first tour there).
2. One province catalog. Today `WebAPI/Services/ProvinceName.cs` (used by `TourController` same-province rule) and `WebAdmin/Services/RegionCatalog.cs` duplicate the name-normalisation rules. `Shared/` is an empty placeholder (0-byte `Shared.csproj` and three 0-byte files in `Shared/Models`, referenced by nothing). Make `Shared/Shared.csproj` a real class library (`net10.0`, nullable + implicit usings on, namespace `FoodGuide.Shared`), delete the 0-byte placeholder model files, move `Region`, `ProvinceInfo` and `RegionCatalog` there, reference Shared from WebAPI and WebAdmin, and make `TourController` use it. Delete `ProvinceName.cs`.

## Context (read first)
- `AGENTS.md`, `PRODUCT.md` (UI rules: Vietnamese UI text, routes unchanged, WCAG AA).
- `WebAdmin/Components/Shared/RegionBrowser.razor` + `RegionBrowserTypes.cs` (tab counts come from `Entries`; other pages — POI, Nội dung, Audio, QR, Thống kê, Tài khoản — use the same component and must keep their current counts). Add an optional way for a page to supply its own count per region/province (e.g. a count selector parameter) rather than changing the default.
- `TourManagement.razor` `LoadTours`, `ProvinceOfTour`, `Summarise`.
- `WebAPI/Controllers/TourController.cs` ~line 309 (`GroupBy(ProvinceName.Key)`), `tests/WebAPI.Tests/TourProvinceRuleTests.cs`, `RegionCatalogTests.cs`, `tests/WebAPI.Tests/WebAPI.Tests.csproj` (it links `RegionCatalog.cs` and `PoiGrouping.cs` from WebAdmin via `<Compile Include ... Link>`).
- **Semantic trap**: `ProvinceName.Key` returns the folded name for an unknown province, so two *different* unknown provinces are different keys; `RegionCatalog.Resolve` maps every unknown name to `Unknown`. The tour same-province rule must keep treating two different unrecognised province names as different (and empty/null as "chưa rõ" as today). Add a `RegionCatalog` method for a comparison key that keeps this behaviour (catalog key when known, folded name otherwise), and keep every existing `TourProvinceRuleTests` case passing (adapt only the call, not the expected values).
- Solution `FoodGuide.Tests.slnx` and `.github/workflows/ci.yml` (CI builds the slnx and WebAdmin): add Shared to the slnx; make sure a clean clone builds.

## Scope (files allowed to change)
`Shared/**`, `WebAPI/WebAPI.csproj`, `WebAPI/Controllers/TourController.cs`, `WebAPI/Services/ProvinceName.cs` (delete), `WebAdmin/WebAdmin.csproj`, `WebAdmin/Services/RegionCatalog.cs` (move), `WebAdmin/**` usings/`_Imports.razor` as needed, `WebAdmin/Components/Shared/RegionBrowser*`, `WebAdmin/Components/Pages/TourManagement.razor(.css)`, `tests/WebAPI.Tests/**`, `tests/e2e/specs/tour*.spec.ts` (if count text changes), `FoodGuide.Tests.slnx`, `README.md` only if it describes the project layout (one line about Shared).

## Out of scope
The MAUI app (do not reference Shared from it), DB/migrations, other pages' behaviour, visual redesign.

## Acceptance
- `dotnet build FoodGuide.Tests.slnx` and `dotnet build WebAdmin/WebAdmin.csproj`: 0 errors, no new warnings.
- `dotnet test FoodGuide.Tests.slnx`: all pass, plus a new test for tour counting per region/province if the counting logic is in testable C# (preferred: a small pure helper).
- e2e: `cd tests/e2e && CI=1 AzureTts__Key=dummy npx playwright test --grep-invert @readme` (needs ports 5841–5843 free; `npm ci` already done? if `node_modules` missing run `npm ci`). All pass. Another session may be using those ports: check with `netstat -ano | grep -E ":584[123] "` and wait if busy.
- Screenshot of `/tour` laptop to `D:/DoAnTMAT/evidence/72/tour-laptop.png` (e2e harness or Playwright script; open it and check the numbers are tour counts).

## Report
Write `.lead/reports/72-tour-counts-shared.md`: summary, files changed, commands + results, open issues. Do not commit, do not push.
