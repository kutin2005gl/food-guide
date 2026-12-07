## Report: 07

Implemented JWT authentication and role-based authorization. The API checks the account’s active status, role, and POI assignment against the database on every bearer-authenticated request. The dashboard stores tokens per circuit, redirects to `/login` on 401, and shows a Vietnamese message on 403. The migration test confirmed that an existing admin row and password hash survived the upgrade.

| Access | Endpoints |
|---|---|
| Public | Login, POI reads, tour and language lists, translations by POI, QR reads, `/p/{poiId}`, analytics and usage event ingestion, static files, Swagger |
| Admin or Staff assigned to the POI | POI update and image upload, translation save and delete, TTS generation, audio queue enqueue |
| Admin only | POI create and delete, tour and language writes, account management, analytics, monitoring and usage reports, translation statistics, audio queue status |

**Files changed** — API authentication, controllers, startup seeding and one EF migration under `WebAPI/`. Dashboard startup, services and Razor components under `WebAdmin/`. Integration tests under `tests/WebAPI.Tests/`. All task changes are within scope. The two `.lead/` entries were already present.

**Verification** — Both projects built with zero errors and no new warnings. WebAdmin still emits its existing `NU1510` warning. All 33 integration tests passed. A live dashboard-client smoke test verified circuit isolation, QR retrieval, 403 feedback, 401 redirection, and logout against a temporary API database. The credential scan found only the legacy placeholder required by the seeder.

**Developer setup** — Set the initial admin password with `dotnet user-secrets set "SeedAdmin:Password" "<password>" --project WebAPI/WebAPI.csproj`. The default username is `admin`. Outside Development, set `Jwt__Key` to a secret of at least 32 UTF-8 bytes. Development generates a temporary key when the setting is absent.

**Open issues** — Changes are uncommitted because the sandbox denied creation of the Git worktree’s `index.lock`. The browser host was unavailable, so the rendered dashboard flow was not verified in a browser.

## Lead review (model: gpt-6.2-sol, xhigh)
- Verdict: merge. Lead fix: the Users page now shows the API's reason when account creation fails.
- Re-ran: API build 0 warning; dashboard build 0 error (existing NU1510); 33/33 tests; no vulnerable packages.
- Manual check on a temporary database (ports 5821/5822): public endpoints 200; anonymous/staff/locked users get 401/403 as expected; admin cannot lock self; dashboard login, POI, QR, statistics, logout and staff view work in Chrome.
- Not checked: MAUI app against the new API.
