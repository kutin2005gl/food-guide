## Report: 12-server-tts

- **Summary** Replaced the fake audio queue with Azure Speech synthesis and a shared MP3 disk cache. The anonymous `GET /api/audio/{poiId}/{language}` serves stored translations for active POIs. Concurrent requests share one synthesis, and cancelling one request leaves the others running. Enqueue retains `audioKey`, `pending`, and its existing authorization. [Azure Speech REST reference](https://learn.microsoft.com/en-us/azure/ai-services/speech-service/rest-text-to-speech)
- **Files changed** Audio and queue controllers, audio cache and provider services, WebAPI startup and configuration, `.gitignore`, and four WebAPI test files. The placeholder queue service was removed.
- **Commands run and results** `dotnet build WebAPI/WebAPI.csproj` passed with zero warnings and errors. `dotnet test tests/WebAPI.Tests --no-restore` passed all 39 tests using a fake speech provider. The default test command encountered a sandbox permission error reading user-level NuGet configuration.
- **Open issues for the lead** The sandbox denied Git index writes, so the changes remain uncommitted. Deployment requires `AzureTts__Key` or Development user secrets. The scoped diff contains no credentials.

## Lead review (model: gpt-6.2-sol, high)
- Verdict: merge. Lead fix: the key is read through normal configuration (`AzureTts:Key`) instead of a custom env var and user-secrets reader; tests force the key to empty.
- Re-ran after merging `develop`: API build 0 warning; 45/45 tests.
- README updated by lead.
- Not checked: a real Azure Speech call (no key yet).

