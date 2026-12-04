# Task 06: API test project, SQLite security patch, configured CORS (roadmap 1.4, 1.5, start of 2.1)

## Goal
The API has an xUnit integration test project, no known vulnerable package, and CORS only allows configured origins.

## Context (read first)
- `AGENTS.md`
- `WebAPI/Program.cs`, `WebAPI/WebAPI.csproj`, `WebAPI/appsettings.json`
- `WebAPI/Data/`, `WebAPI/Controllers/PoiController.cs`, `WebAPI/Controllers/LanguageController.cs`

## Exact scope (files you may change)
- `tests/WebAPI.Tests/**` (new)
- `FoodGuide.Tests.slnx` or `.sln` at repo root (new; contains `WebAPI`, `Shared` if referenced, and the test project)
- `WebAPI/Program.cs`, `WebAPI/WebAPI.csproj`, `WebAPI/appsettings.json`

## Requirements
1. `tests/WebAPI.Tests`: net10.0, xUnit, `Microsoft.AspNetCore.Mvc.Testing`. A reusable factory runs the real app against an isolated SQLite in-memory database (open connection kept for the factory lifetime, migrations and seeders applied by the app as today). Tests never touch `WebAPI/FoodGuide.db*` or the network.
2. Upgrade packages so `NU1903` (`SQLitePCLRaw.lib.e_sqlite3`) is gone. Prefer the smallest change; do not move to a new EF Core major version.
3. CORS: allowed origins come from `Cors:AllowedOrigins` (string array). Default in `appsettings.json`: `["http://localhost:5110"]`. Missing or empty means no cross-origin access. Reject `*` and values that are not absolute http/https origins at startup with a clear message. Overridable with `Cors__AllowedOrigins__0`.
4. Tests: app starts and migrates; supported languages are seeded; `GET /api/poi` returns 200; CORS preflight from an allowed origin gets `Access-Control-Allow-Origin`; a preflight from another origin does not.

## Out of scope
Authentication/authorization (task 07), controllers, WebAdmin, MAUI, README, CI.

## Safety
Ports 5000, 5001 and 5110 may be in use; do not stop any process you did not start. Do not run the API against the real database.

## Acceptance criteria
1. `dotnet build WebAPI/WebAPI.csproj` succeeds with 0 errors and no `NU1903`.
2. `dotnet test tests/WebAPI.Tests` passes.
3. `dotnet list tests/WebAPI.Tests package --vulnerable --include-transitive` reports nothing.
4. `git status --short` shows only files in scope (no `bin/`, `obj/`, `*.db*`).

## Commit
`test: add API integration tests` and `fix: restrict CORS and patch SQLite package` (the sandbox may block `git commit`; if so, leave changes uncommitted and say so).

## Report format
```
## Report: 06
- Summary: …
- Files changed: …
- Commands run + result: …
- Open issues / questions for lead: …
```
