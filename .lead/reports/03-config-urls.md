## Report: 03

- Model: Codex (GPT-6)
- Summary: Moved service URLs into configuration for WebAPI, WebAdmin, and MAUI. The public landing page uses the request origin and `#` when its settings are blank. WebAdmin validates `Api:BaseUrl` at startup. MAUI embeds `ApiBaseUrl` at build time. The `ngrok-skip-browser-warning` headers are still present.
- Files changed: `WebAPI/appsettings.json`, `WebAPI/WebAPI.csproj`, `WebAPI/Controllers/PublicPoiController.cs`, `WebAdmin/Program.cs`, `WebAdmin/appsettings.json`, `WebAdmin/Components/Pages/QrManagement.razor`, `FoodGuideApp.csproj`, and `Services/AppConfig.cs` in the MAUI project. Deleted the unused `Services/ApiConfig.cs`.
- Commands run + result:
  - `dotnet build` passed for WebAPI, WebAdmin, and Windows MAUI with zero errors and no new warnings. The Windows MAUI baseline was 15 warnings. Android build skipped per the brief. There is no test project.
  - Both required `git grep` checks returned zero matches. `git diff --check` passed.
  - With a temporary SQLite database, `GET /api/Qr/settings` returned `http://127.0.0.1:5811` with `PublicBaseUrl` unset and `https://example.test` on port 5812 with the environment override. Whitespace and isolated user-secrets checks passed. The landing-page download link used `#` for blank values.
  - WebAdmin served `/login` with the default and overridden URL during smoke tests with Windows Event Log disabled for the sandbox. Blank and FTP URLs failed startup with an `Api:BaseUrl` message.
  - The Windows MAUI override build used explicit Windows SDK paths. Reflection confirmed `https://example.test` in both the compiled metadata and `AppConfig.BaseUrl`. A temporary `.csproj.user` also supplied the expected metadata value.
- Open issues / questions for lead: **Commit blocked.** Git denied creation of the worktree’s `index.lock` during staging and the direct commit attempt. The nine changes are uncommitted on `codex/config-urls`. `/api/Qr/settings` exposes the raw `appDownloadUrl` value. Applying the `#` fallback to that JSON field would require changing `QrController.cs`, which is outside the brief’s scope.