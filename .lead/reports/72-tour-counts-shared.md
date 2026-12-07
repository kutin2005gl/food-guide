# Report 72: Tour counts + province catalog in Shared

Worker: Claude Sonnet 5.5 (code + unit tests + e2e spec). Its session was stopped while the e2e suite ran in the background (10 min background ceiling of `claude -p`), so the lead finished: review, build, test, e2e, screenshot, this report.

## Summary
- `Shared/` is now a real class library (`net10.0`, namespace `FoodGuide.Shared`) holding `Region`, `ProvinceInfo`, `RegionCatalog`; WebAPI and WebAdmin reference it. The 0-byte placeholder files are gone. `WebAPI/Services/ProvinceName.cs` is deleted.
- `RegionCatalog.ComparisonKey` replaces `ProvinceName.Key` for the tour same-province rule: catalog key when the province is known, folded name otherwise (two different unknown names stay different).
- `RegionBrowser` takes optional `Counts` (per province key). Default = number of entries, so POI/Nội dung/Audio/QR/Thống kê/Tài khoản are unchanged. The Tour page passes tour counts (`ProvinceCounts`); provinces with points but no tour still show 0.
- `PoiCategories` moved out of the old RegionCatalog.cs into `WebAdmin/Services/PoiCategories.cs` (admin-only).

## Commands (lead)
- `dotnet build FoodGuide.Tests.slnx`: 0 warnings, 0 errors. `dotnet build WebAdmin`: 0 errors (NU1510 pre-existing).
- `dotnet test FoodGuide.Tests.slnx`: 216 passed (new: ProvinceCountsTests, UnrecognisedProvinceNamesStayDistinct).
- e2e `CI=1 AzureTts__Key=dummy node run.mjs --grep-invert @readme`: 61 passed (new: tour counts spec, phone + laptop).
- Screenshot `D:/DoAnTMAT/evidence/72/tour-laptop.png`: tabs 5 / 4 / 0 / 1 = tours.

## Open issues
- None blocking. The MAUI app does not reference Shared (out of scope).
