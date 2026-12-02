## Report: 21-t0-backend-coverage

- **Summary** — Added 20 integration tests. All 68 pass, and WebAPI line coverage rose from **86.76% to 96.30%**. CI now publishes the percentage in its log and job summary without a coverage threshold.
- **Files changed** — `tests/WebAPI.Tests/`, `.github/workflows/ci.yml`, and the [task report](D:/DoAnTMAT/feature_update/wt-codex-coverage/.lead/reports/21-t0-backend-coverage.md). No commit was made.
- **Verification** — `dotnet build` passed with zero warnings. `dotnet test tests/WebAPI.Tests` and the Release coverage run each passed all 68 tests. The coverage summary was verified locally. The hosted workflow has yet to run. The dashboard build passed with its existing `NU1510` warning.
- **Open issue** — Valid tour create and update requests save their changes, then fail to serialize the response because of a circular reference. Success-path tests for those two requests are pending a WebAPI fix.