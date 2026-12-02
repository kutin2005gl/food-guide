## Report: 15-d2-seed-db

- **Summary** Fresh WebAPI databases now seed seven Vĩnh Khánh POIs, six narrations per stop, and one walking tour. The updater previews by default. `--apply` backs up the SQLite database before updating records by name and preserves unrelated rows.
- **Files changed** Updated WebAPI seeding and tests, added the updater under `tools/update-real-db/`, and documented how to run it in the [task report](/D:/DoAnTMAT/feature_update/wt-codex-seed-db/.lead/reports/15-d2-seed-db.md).
- **Verification** Build passed with 0 warnings and 0 errors. All 48 tests passed, including two updater runs on a temporary copy with no duplicate rows.
- **Open issue** The D1 coordinates passed District 4 bounds checks. Storefront-level accuracy remains unverified.

The real database was not accessed. No Git commit was made.