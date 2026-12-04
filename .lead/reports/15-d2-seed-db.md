# Report: 15-d2-seed-db

## Summary

- Fresh WebAPI startup seeds the seven D1 Vĩnh Khánh POIs and one walking tour in D1 order. Each stop has narration in Vietnamese, English, Mandarin Chinese, Japanese, Korean and French. The Vietnamese narration is verbatim from D1. The five translations per stop are 60–90 words using locale-aware segmentation.
- The updater previews by default. An explicit `--apply` creates a timestamped SQLite backup beside the selected database and then commits the update in one transaction. The backup includes committed WAL data.
- The updater matches POIs and the tour by exact name. It retains unrelated rows, existing POI IDs, active flags, creation dates and images. Additional stops already in the matched tour follow the seven D1 stops in their previous relative order.

## Files changed

- `WebAPI/Data/VinhKhanhContent.cs` and `WebAPI/Data/VinhKhanhSeeder.cs` contain the D1 catalog and shared seed/upsert logic.
- `WebAPI/Program.cs`, `WebAPI/Data/AppDbContext.cs`, `WebAPI/Migrations/AppDbContextModelSnapshot.cs` and `WebAPI/Migrations/20261202000000_RemoveModelManagedDemoPois.cs` move demo seed ownership out of the EF model and enable the catalog on fresh startup. The migration preserves existing rows.
- `tools/update-real-db/UpdateRealDb.csproj`, `tools/update-real-db/Program.cs` and `tools/update-real-db/update-real-db.ps1` implement the updater.
- `tests/WebAPI.Tests/VinhKhanhSeedTests.cs`, `tests/WebAPI.Tests/WebAPI.Tests.csproj` and `tests/WebAPI.Tests/AudioTests.cs` cover fresh and existing databases, dry-run, backups and idempotency. The missing-audio-translation test now removes its own Japanese translation fixture.

## Verification

- `dotnet build FoodGuide.Tests.slnx --no-restore --disable-build-servers` passed with 0 warnings and 0 errors.
- `dotnet test tests/WebAPI.Tests --no-build --no-restore --disable-build-servers` passed all 48 tests. The updater previewed and applied twice to a temporary database copy. The test verified backup contents, preservation of old rows and stable POI, translation and tour-stop IDs.
- `tools/update-real-db/update-real-db.ps1 --help` exited successfully.
- The sandbox denied access to the user NuGet configuration. Restore succeeded with a writable temporary configuration, the existing local cache and the exact missing package downloaded separately from NuGet.org.

## Running the updater

From the main checkout serving API port 5200, resolve the `WebAPI/FoodGuide.db` path identified in STATUS. Preview first, and use the second command when ready to apply.

```powershell
$db = (Resolve-Path 'WebAPI/FoodGuide.db').Path
.\tools\update-real-db\update-real-db.ps1 --db $db --dry-run
.\tools\update-real-db\update-real-db.ps1 --db $db --apply
```

The updater prints the full backup path before committing. Omitting `--dry-run` also previews. The real database was outside the test run, and the running API and dashboard were left alone.

## Open issues

- The seven coordinates are D1 estimates. District 4 bounds were tested, and storefront-level accuracy remains unverified.
