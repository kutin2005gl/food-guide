# Task 54b — Finish merging develop (task 53) into the task 54 branch

Worker: Codex `gpt-6.2-sol`, effort medium. Worktree `D:/DoAnTMAT/feature_update/wt-codex-food-street-import`, branch `codex/food-street-import`. A `git merge foodguide/develop` is IN PROGRESS with one conflict in `WebAPI/Controllers/TourController.cs`.

## Goal
Keep BOTH features:
- task 53 (from develop): `GET /api/Tour?lat=&lng=` with `DistanceMeters` / `DistanceGroup`, validation 400, thresholds constants.
- task 54 (this branch): unverified POIs hidden from visitors (`canViewUnverified` / `User.CanViewUnverifiedPois()` in `ProjectTours`).

## Scope
1. Resolve the conflict in `TourController.cs` (no other file may change except tests).
2. The distance computation (the `stops` query added by task 53) must ignore unverified POIs for visitors (same rule as the stop list): a tour whose only POIs are unverified gets no distance and is ranked last.
3. Add xUnit test(s) in `tests/WebAPI.Tests/TourTests.cs` or `PoiReviewTests.cs`: unverified POI near the user does not make a tour "near" for an anonymous visitor.
4. Do NOT run `git commit` (the lead finishes the merge commit). Leave the resolved file staged-ready (no conflict markers).

## Acceptance
`dotnet build WebAPI/WebAPI.csproj --no-restore` 0 errors 0 warnings; `dotnet test FoodGuide.Tests.slnx --no-restore` all pass (state the count; expect ≥ 108). Same error twice → stop, write "Cần hỗ trợ".

## Report `.lead/reports/54b-merge-develop.md`
Summary · how the conflict was resolved · commands + results.
