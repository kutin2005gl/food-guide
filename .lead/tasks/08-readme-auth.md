# Task 08: README for authentication, setup and tests

## Goal
`README.md` matches the current code after tasks 06 and 07.

## Context (read first)
- `AGENTS.md`, `README.md`, `.lead/reports/06-tests-hardening.md`, `.lead/reports/07-jwt-auth.md`
- `WebAPI/Program.cs`, `WebAPI/Authentication/`, `WebAPI/Data/SeedAdmin.cs`, `WebAPI/appsettings.json`

## Exact scope
- `README.md` only.

## Requirements
1. Setup: how to set the first admin password with `dotnet user-secrets set "SeedAdmin:Password" "<password>" --project WebAPI/WebAPI.csproj` (default user `admin`). Remove any old default password. Use placeholders, never a real password or key.
2. Configuration table: `Jwt:Key` (required outside Development, at least 32 bytes), `Jwt:LifetimeMinutes`, `SeedAdmin:*`, `Cors:AllowedOrigins`.
3. Roles: short table of public, Staff and Admin access, matching the code.
4. How to run tests: `dotnet test tests/WebAPI.Tests`.
5. Known issues section: remove items that tasks 06 and 07 fixed; keep the others. Do not invent features.
6. Keep the README language and structure.

## Rules
Do not run shell commands; the lead verifies. Do not commit. Print the report as your final answer.

## Report format
```
## Report: 08
- Summary: …
- Files changed: …
- Open issues / questions for lead: …
```
