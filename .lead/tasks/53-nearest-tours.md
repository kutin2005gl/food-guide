# Task 53 — Tour tab sorted by distance ("Gần bạn" / "Tỉnh lân cận" / "Nơi khác")

Worker: Codex `gpt-6.2-sol`, effort medium. Branch `codex/nearest-tours` from `develop` (after PR #69, which added `Services/LocationProvider.cs`), worktree `../wt-codex-nearest-tours`.
Owner approved 2026-12-06 (wave B): tours sorted by distance, filtering done by the backend.

## Context (read first)
- `AGENTS.md`.
- API: `WebAPI/Controllers/TourController.cs` (`GetAll`, `ProjectTours`), `WebAPI/Models/TourResponseDto.cs`, `Models/Entities/Tour.cs`, `TourPoi.cs`, POI entity (Latitude/Longitude). Tests: `tests/WebAPI.Tests/TourTests.cs`.
- App: `mobile-app/FoodGuideApp/TourPage.xaml(.cs)`, `Services/TourApiService.cs` (incl. offline cache from task 41), `Models/Tour.cs`, `Services/LocationProvider.cs` (`GetApproximateLocationAsync()`: device location or chosen province), `Services/LocalizationHelper.cs` (6 languages).

## Scope
### API
1. `GET /api/Tour?lang=..&lat=..&lng=..`: `lat`/`lng` optional. Out of range (lat ∉ [-90,90], lng ∉ [-180,180]) or only one of them → 400 with a Vietnamese message.
2. When given: each tour gets `DistanceMeters` = distance (haversine) from the point to the NEAREST active POI with valid coordinates in that tour, and `DistanceGroup`: `near` (≤ 25 km), `region` (≤ 150 km), `far` (> 150 km or no coordinates). Response sorted by distance (tours without coordinates last). Put the thresholds in one place (constants or options).
3. Without `lat`/`lng`: response identical to today (fields null), so old app builds keep working.
4. Compute in memory after loading (tour count is small); keep the existing translation/backfill behaviour unchanged.
5. xUnit tests: sorting, the 3 groups, nearest-POI rule, tour without coordinates, validation 400, no-lat/lng backward compatibility.

### App
6. TourPage asks `LocationProvider.GetApproximateLocationAsync()` once per load and passes lat/lng; shows section headers "Gần bạn" / "Tỉnh lân cận" / "Nơi khác" (6 languages) and the distance on each card ("1,2 km", "850 m"; mono style already used for numbers). No location (disabled, denied and no province) → current list, no headers.
7. Offline cache still works: a cached list is shown without distances if the API is unreachable.
8. Do not start continuous GPS tracking here.

## Out of scope
Food-street data import, WebAdmin, POI list page, narration. Do not touch API 5200, dashboard 5210, ngrok, the real DB. Do not commit (lead commits).

## Acceptance
- `dotnet build WebAPI/WebAPI.csproj` 0 errors 0 warnings; `dotnet test FoodGuide.Tests.slnx --no-restore` all pass (state the count).
- App: `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android` 0 errors. If your sandbox cannot build Android or run adb, say so under "Cần hỗ trợ" and stop there; the lead will give the emulator part to another worker.
- Same error twice after 2 attempts → stop, write "Cần hỗ trợ" (error, what you tried, log path).

## Report (`.lead/reports/53-nearest-tours.md`)
Summary · files changed · commands + results · open issues / Cần hỗ trợ.
