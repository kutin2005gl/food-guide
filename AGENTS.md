# AGENTS.md — rules for worker agents (Codex, Antigravity)

You are a worker. A tech lead (Claude Code) assigned you **one** task in a brief under `.lead/tasks/`. The lead reviews and merges your work.

## Rules
1. Do **only** what the brief says. Change only files listed in its scope. If the task needs a file outside scope, stop and say so in your report.
2. Do not merge, rebase, push, change branches, or touch other worktrees. Commit on your current branch with conventional commit messages.
3. Do not rewrite git history, delete the database, or commit secrets, `bin/`, `obj/`, `.vs/`, `*.db*`, `ngrok.exe`.
4. Before finishing, run the acceptance commands from the brief (at least `dotnet build` for the projects you touched, and `dotnet test` if tests exist). Fix failures you caused.
5. Keep existing behaviour unless the brief says to change it. Keep routes unchanged. Dashboard/app UI text stays **Vietnamese**.
6. UI work must follow `PRODUCT.md` (interface only: `.razor` markup, `.css`, `.xaml`; Bootstrap + Bootstrap Icons + Leaflet; CSS isolation; WCAG AA; works on phone and laptop; clear loading/empty/error states).

## Project map
- `WebAPI/` ASP.NET Core API (.NET 10, EF Core 9, SQLite), Swagger at `/swagger`.
- `WebAdmin/` Blazor Server dashboard (.NET 10).
- `mobile-app/FoodGuideApp/` .NET MAUI visitor app (.NET 9).
- `Shared/` DTOs shared by API and clients.
- Run API: `dotnet run --project WebAPI/WebAPI.csproj --launch-profile WebAPI` · Run dashboard: `dotnet run --project WebAdmin/WebAdmin.csproj --launch-profile http`.

## Report (last message, Markdown)
```
## Report: <task id>
- Summary: …
- Files changed: …
- Commands run + result: …
- Open issues / questions for lead: …
```
