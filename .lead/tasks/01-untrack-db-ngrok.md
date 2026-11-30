# Task 01: stop tracking the database and ngrok.exe (roadmap 0.2)

## Goal
`WebAPI/FoodGuide.db*` and `WebAPI/ngrok.exe` are no longer tracked by git, and a clean clone still produces a usable database from migrations + seed data.

## Context (read first)
- `AGENTS.md`, `.gitignore`
- `WebAPI/Program.cs` (runs `Database.Migrate()` at startup)
- `WebAPI/Data/AppDbContext.cs` (seeds 3 POIs, translations and an admin; seeds no supported languages)
- The `SupportedLanguage` model and the code that reads it (language controller, translation service)

## Exact scope (files you may change)
- `.gitignore`
- Untrack with `git rm --cached` only: `WebAPI/FoodGuide.db`, `WebAPI/FoodGuide.db-shm`, `WebAPI/FoodGuide.db-wal`, `WebAPI/ngrok.exe`
- `WebAPI/Program.cs` (only to call the seeder after migration)
- New file `WebAPI/Data/SupportedLanguageSeeder.cs`

## Requirements
1. Add `*.db`, `*.db-shm`, `*.db-wal` and `ngrok.exe` to `.gitignore`.
2. At startup, after `Migrate()`, insert the supported languages `vi`, `en`, `zh`, `ko`, `ja`, `fr` **only when the table is empty**. An existing database with any language row must stay untouched. Take the name and voice values from what the model and existing data use (you may read the committed DB, read-only).
3. Do not add or edit EF Core migrations or `HasData`.

## Out of scope
README and docs (the lead updates them), admin seed or password (Phase 1), URLs and config, git history rewriting.

## Safety
- Never delete a `.db` file from disk outside temporary files you created.
- Ports 5000 and 5110 are in use. Do not stop any running process. Run your check on another port with a temporary database.

## Acceptance criteria
1. `dotnet build WebAPI/WebAPI.csproj` succeeds with no new warnings (baseline: only NU1903 for `SQLitePCLRaw.lib.e_sqlite3`).
2. `git ls-files | grep -E '\.db|ngrok'` returns nothing.
3. With `ConnectionStrings__DefaultConnection="Data Source=<temp file>"` and `dotnet run --project WebAPI/WebAPI.csproj --no-launch-profile --urls http://localhost:5801`: `GET /api/Language` returns exactly the 6 codes and `GET /api/Poi` returns the seeded POIs.
4. Restart against the same temporary database: still exactly 6 languages. Stop your process and delete the temporary database afterwards.

There is no test project yet (Phase 2.1), so report the runtime checks above as evidence.

## Commit
`chore: stop tracking local database and ngrok binary` and `feat: seed supported languages on empty database`.

## Report format
```
## Report: 01
- Summary: …
- Files changed: …
- Commands run + result: …
- Open issues / questions for lead: …
```
