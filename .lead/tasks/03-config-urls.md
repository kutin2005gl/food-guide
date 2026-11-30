# Task 03: move hard-coded URLs into per-environment config (roadmap 0.4)

## Goal
No ngrok, Google Drive or environment-specific URL is hard-coded in C# or razor code, and no personal URL is committed in settings files. Local development works with zero extra setup.

## Context (read first)
- `AGENTS.md`
- `WebAPI/appsettings.json`, `WebAPI/Controllers/QrController.cs`, `WebAPI/Controllers/PublicPoiController.cs`
- `WebAdmin/Program.cs`, `WebAdmin/Components/Pages/QrManagement.razor`
- `mobile-app/FoodGuideApp/Services/AppConfig.cs`, `ApiConfig.cs`, `FoodGuideApp.csproj`, `Platforms/Android/AndroidManifest.xml`

## Exact scope (files you may change)
- `WebAPI/appsettings.json`, `WebAPI/WebAPI.csproj` (only to add `UserSecretsId`)
- `WebAPI/Controllers/PublicPoiController.cs` (config fallback handling only)
- `WebAdmin/Program.cs`, `WebAdmin/appsettings.json`
- `WebAdmin/Components/Pages/QrManagement.razor` (`@code` and injections only; no markup or UI text changes)
- `mobile-app/FoodGuideApp/Services/AppConfig.cs`, `mobile-app/FoodGuideApp/Services/ApiConfig.cs`, `mobile-app/FoodGuideApp/FoodGuideApp.csproj`

## Requirements
1. API: `PublicBaseUrl` and `AppDownloadUrl` are empty strings in `appsettings.json`. Empty or whitespace must behave like "not set": public base URL falls back to the request scheme and host, download link falls back to `#`. Overrides work through env vars and user-secrets.
2. Dashboard: API address comes from `Api:BaseUrl` (default `http://localhost:5000` in `appsettings.json`, overridable with `Api__BaseUrl`). Fail at startup with a clear message if it is missing or not an absolute http/https URL. `QrManagement.razor` has no literal URL left.
3. MAUI: delete `ApiConfig.cs` if it is unused. `AppConfig.BaseUrl` comes from the MSBuild property `ApiBaseUrl`, embedded at build time (for example as assembly metadata). Defaults: Android `http://10.0.2.2:5000`, Windows `http://localhost:5000`. A developer overrides it with `-p:ApiBaseUrl=...` or in `FoodGuideApp.csproj.user` (already git-ignored). Existing callers of `AppConfig.BaseUrl` keep working.
4. Keep the `ngrok-skip-browser-warning` headers.

## Out of scope
`README.md` and docs (the lead updates them), `.gitignore`, `WebAPI/Program.cs`, `launchSettings.json`, CORS, authentication, `AzureTts`.

## Safety
Ports 5000 and 5110 are in use, and 5801 belongs to a parallel task. Do not stop any process you did not start. Use ports 5811-5819 and a temporary database (`ConnectionStrings__DefaultConnection`).

## Acceptance criteria
1. `dotnet build WebAPI/WebAPI.csproj` and `dotnet build WebAdmin/WebAdmin.csproj` succeed with no new warnings.
2. `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-windows10.0.19041.0` succeeds with 0 errors and no new warnings (baseline: 15 warnings). No Android SDK is installed here, so state that Android was not built.
3. `git grep -nE 'ngrok-free|drive\.google\.com' -- . ':!*.md' ':!.lead'` returns nothing.
4. `git grep -n 'localhost:5000' -- '*.cs' '*.razor'` returns nothing.
5. On a temporary port, show `GET /api/Qr/settings` with `PublicBaseUrl` unset and with it set through an env var.
6. Show that a MAUI build with `-p:ApiBaseUrl=https://example.test` embeds that value.

There is no test project yet (Phase 2.1), so report the checks above as evidence.

## Commit
`refactor: load service URLs from configuration`

## Report format
```
## Report: 03
- Summary: …
- Files changed: …
- Commands run + result: …
- Open issues / questions for lead: …
```
