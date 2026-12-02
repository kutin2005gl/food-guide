## Report: 15-d2-seed-db

- **Summary** — New databases seed seven Vĩnh Khánh POIs, 42 narrations across six languages, and one walking tour. The updater defaults to dry-run and creates a timestamped SQLite backup before applying changes.
- **Files changed** — WebAPI startup and seed data, the [database updater](D:/DoAnTMAT/feature_update/wt-codex-seed-db/tools/update-real-db/Update-RealDb.ps1), and WebAPI tests. The [lead report](D:/DoAnTMAT/feature_update/wt-codex-seed-db/.lead/reports/15-d2-seed-db.md) includes the commands for previewing and applying the update.
- **Verification** — After an offline NuGet restore, `dotnet build --no-restore` passed with zero warnings. `dotnet test tests/WebAPI.Tests --no-restore` passed all 47 tests. The second apply left the test database copy byte-for-byte unchanged.
- **Open issues** — D1 coordinates remain estimates. Six Vietnamese narrations exceed 90 whitespace-delimited words because the D1 text was preserved. Chinese and Japanese word counts were unverified. An interruption between first migration and seeding can require running the updater.

The live database and services were untouched. No commit was made.