# Task 07: JWT authentication and role-based authorization (roadmap 1.1, 1.2, 1.3)

## Goal
Every non-public API endpoint needs a valid JWT and the right role. The dashboard keeps working. The MAUI app keeps working without changes.

## Context (read first)
- `AGENTS.md`
- `WebAPI/Program.cs`, `WebAPI/Controllers/*.cs`, `WebAPI/Data/*.cs`, `WebAPI/Models/Entities/AdminUser.cs`
- `WebAdmin/Program.cs`, `WebAdmin/Services/UserSession.cs`, `WebAdmin/Components/**` (NavMenu shows which pages are Admin-only)
- `mobile-app/FoodGuideApp/Services/*.cs` (read only: these calls must stay anonymous)
- `tests/WebAPI.Tests/`

## Exact scope (files you may change)
- `WebAPI/**` (including one new EF migration if the model changes)
- `WebAdmin/Program.cs`, `WebAdmin/Services/**`, `WebAdmin/Components/**` (`@code`, injections and the minimum markup needed; no redesign, keep Vietnamese UI text and routes)
- `tests/WebAPI.Tests/**`

## Requirements
1. JWT bearer. `POST /api/Auth/login` keeps its current response fields and adds `token` and `expiresAt`. Config: `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`, `Jwt:LifetimeMinutes` (default 480). No key in source or committed settings. If `Jwt:Key` is empty: in Development use a random per-process key and log a warning; in any other environment fail at startup with a clear message. Reject keys shorter than 32 bytes.
2. Secure by default: a fallback policy requires authentication, and public endpoints are marked `[AllowAnonymous]`.
   - Public: login; `GET /api/Poi`, `GET /api/Poi/{id}`; `GET /api/Tour`; `GET /api/Language`; `GET /api/Translation/{poiId}`; all `GET /api/Qr/*`; `GET /p/{poiId}`; `POST /api/Analytics/event`; `POST /api/Usage/events`; static files and Swagger.
   - Admin or the Staff assigned to that POI: update POI, upload POI image, create/delete translations (check the POI of the translation, not only the request), generate TTS for a POI, and any other per-POI write.
   - Admin only: create/delete POI, tour writes, language writes, all user management including `register`, analytics, monitoring and usage reports.
   - Any other endpoint: pick the strictest rule that keeps current dashboard behaviour, and list your choice in the report.
3. On every authenticated request, a user that no longer exists or is inactive is rejected, and role and assigned POI come from the database (a lock or reassignment takes effect immediately).
4. `register`: Admin only; role must be exactly `Admin` or `Staff`; Staff `PoiId`, when given, must exist; password at least 8 characters; `CreatedAt` is the current UTC time. An admin cannot lock their own account.
5. Login returns one generic Vietnamese message for unknown user and wrong password, and a malformed stored hash must not cause a 500.
6. Seed admin: no password or password hash in source (old migrations stay untouched). The existing seeded row has an unusable placeholder hash. A startup seeder reads `SeedAdmin:Password` (and `SeedAdmin:Username`, default `admin`): it creates the admin if none exists, or sets the password only when that account still has the placeholder hash. It never overwrites a real password. Without the setting, log how to set it with `dotnet user-secrets`.
   **Data safety:** if you remove the `HasData` admin, the new migration must NOT delete or modify any existing `AdminUsers` row (EF will scaffold a `DeleteData`; remove it). Add a test that migrates a database with a real admin hash to the latest version and proves the row is unchanged.
7. Dashboard: keep the token in the per-circuit `UserSession` (never in logs or URLs) and send it on every API call. Do not resolve `UserSession` inside an `HttpMessageHandler` (handler scopes differ from the circuit scope); use a circuit-scoped service that creates the client. On 401, log out and go to `/login`. On 403, show a Vietnamese message. `logout` clears the token. Admin-only pages stay hidden from Staff.
8. Swagger UI can send a bearer token.
9. Integration tests: anonymous allowed on public endpoints; 401 anonymous and 403 wrong role on protected ones; Staff own POI allowed and other POI forbidden; locked user rejected with an old token; register rules; login failures; seeder behaviour. Add a test that enumerates all controller endpoints so a new endpoint cannot be anonymous without being in the allowlist. Tests use their own test key and in-memory database.

## Out of scope
MAUI code, README and docs, CORS (done in task 06), refresh tokens, rate limiting, UI redesign.

## Safety
Ports 5000, 5001 and 5110 are in use; do not stop any process you did not start. Never open or modify a real `FoodGuide.db`. For manual runs use ports 5821-5829 and a temporary database (`ConnectionStrings__DefaultConnection`).

## Acceptance criteria
1. `dotnet build WebAPI/WebAPI.csproj` and `dotnet build WebAdmin/WebAdmin.csproj`: 0 errors, no new warnings.
2. `dotnet test tests/WebAPI.Tests` passes.
3. `git grep -nE 'admin123|\$2[aby]\$[0-9]{2}\$' -- WebAPI ':!WebAPI/Migrations'` finds nothing except the placeholder constant the seeder needs to recognise it.
4. `git status --short` shows only files in scope.

## Commit
`feat: add JWT authentication and role-based authorization` (if the sandbox blocks `git commit`, leave changes uncommitted and say so).

## Report format
```
## Report: 07
- Summary: …
- Endpoint access table: …
- Files changed: …
- Commands run + result: …
- Setup steps for a developer: …
- Open issues / questions for lead: …
```
