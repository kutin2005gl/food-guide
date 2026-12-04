# Task 04: bring README.md up to date after Phase 0

## Goal
`README.md` matches the code after tasks 01 to 03.

## Context (read first)
- `AGENTS.md`
- `README.md`
- `.lead/reports/01-untrack-db-ngrok.md`, `.lead/reports/03-config-urls.md`
- `WebAPI/appsettings.json`, `WebAdmin/appsettings.json`, `WebAdmin/Program.cs`
- `mobile-app/FoodGuideApp/FoodGuideApp.csproj`, `mobile-app/FoodGuideApp/Services/AppConfig.cs`
- `WebAPI/Data/SupportedLanguageSeeder.cs`

## Exact scope (files you may change)
- `README.md` only

## What changed
1. The database and `ngrok.exe` are not in the repository. On first run the API creates the database with 3 sample POIs, their Vietnamese and English narration, and 6 supported languages.
2. `PublicBaseUrl` and `AppDownloadUrl` are empty by default (request origin and `#`). Override with environment variables or `dotnet user-secrets set <key> <value> --project WebAPI`. Note that user-secrets load only in the Development environment: check `launchSettings.json` before documenting it.
3. Dashboard API address: `Api:BaseUrl` in `WebAdmin/appsettings.json`, env var `Api__BaseUrl`.
4. App API address: MSBuild property `ApiBaseUrl` (`-p:ApiBaseUrl=...` or `FoodGuideApp.csproj.user`). Defaults: Android `http://10.0.2.2:5000`, Windows `http://localhost:5000`. It is embedded at build time; do not tell readers to edit `AppConfig.cs`.
5. `ApiConfig.cs` no longer exists.

## Requirements
- Update only the sections that are now wrong: project structure, getting started, accounts, ngrok step, configuration table, troubleshooting, limitations.
- The statement about the seeded `admin` account being unusable stays true for a new database; remove the part about the included `FoodGuide.db`.
- Keep the table of contents, anchors, language (English), diagrams and all other content. No new sections, no invented features, no badges or screenshots.
- ngrok stays documented as an optional separate download for testing on a physical phone.

## Out of scope
All code, `docs/`, `PRODUCT.md`, `CLAUDE.md`, `.lead/`.

## Acceptance criteria
1. `README.md` contains no mention of `ApiConfig`, of an included database, or of editing `AppConfig.cs` or `WebAdmin/Program.cs` to change an address.
2. Every file link in `README.md` points to an existing file.
3. `git status` shows only `README.md` changed.

Do not commit; the lead commits after review.

## Report format
End your answer with:
```
## Report: 04
- Model: …
- Summary: …
- Files changed: …
- Commands run + result: …
- Open issues / questions for lead: …
```
