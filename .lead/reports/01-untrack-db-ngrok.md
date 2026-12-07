## Report: 01

- Model: GPT-6.
- Summary: Added ignore rules for SQLite files and `ngrok.exe`. WebAPI now seeds the six supported languages after migration when the language table is empty, using the names and voices from the committed database.
- Files changed: `.gitignore`, `WebAPI/Program.cs`, and `WebAPI/Data/SupportedLanguageSeeder.cs`.
- Commands run + result: `dotnet build WebAPI/WebAPI.csproj` passed with only the baseline `NU1903` warning. On port 5801, the built WebAPI returned exactly `vi`, `en`, `zh`, `ko`, `ja`, and `fr` plus the three seeded POIs. A restart returned the same six rows, and a separate restart with a single customized row preserved it. The test processes were stopped and the temporary databases removed.
- Open issues for lead: Git could not create the worktree’s `index.lock` because access was denied. The three database files and `ngrok.exe` remain tracked and intact on disk. Both requested commits are pending.