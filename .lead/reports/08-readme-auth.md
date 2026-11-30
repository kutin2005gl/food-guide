## Report: 08
- Summary: Updated [README.md](file:///D:/DoAnTMAT/feature_update/wt-agy-readme/README.md) to reflect the changes from tasks 06 and 07:
  - Replaced the old `POST /api/Auth/register` account setup instructions in `#### Accounts` with `dotnet user-secrets set "SeedAdmin:Password" "<password>" --project WebAPI/WebAPI.csproj` (default username `admin`, optional `SeedAdmin:Username`), using placeholders only.
  - Added `Jwt:Key`, `Jwt:LifetimeMinutes`, `SeedAdmin:Username` / `SeedAdmin:Password`, and `Cors:AllowedOrigins` to `## 7. Configuration`.
  - Updated `### Admin dashboard` and added `### API access and roles` under `## 8. API reference` documenting Public, Admin or Staff (assigned POI only), and Admin-only endpoint access.
  - Added `### Running tests` (`dotnet test tests/WebAPI.Tests`) under `## 6. Getting started` and added `WebAPI/Authentication/` and `tests/WebAPI.Tests/` to `## 5. Project structure`.
  - Removed resolved items (unauthenticated API, open CORS, vulnerable `SQLitePCLRaw.lib.e_sqlite3` dependency, and adding API auth/automated tests) from `## 13. Limitations and future work`.
- Files changed: [README.md](file:///D:/DoAnTMAT/feature_update/wt-agy-readme/README.md)
- Open issues / questions for lead: None. Shell commands and git commits were skipped per task instructions.


## Lead review (model: gemini-4-hydrogen-medium)
- Verdict: merge. Diff checked against Program.cs, SeedAdmin.cs and the endpoint access table. No secrets or default passwords in README.
