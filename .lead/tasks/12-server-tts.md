# Task 12: real server-side TTS (roadmap 2.4)

- **Agent:** Codex (`gpt-6.2-sol`, high).
- **Goal:** replace the placeholder audio queue (it returns fake keys) with real text-to-speech, so devices without a TTS voice can play narration from the server.
- **Context:** `WebAPI/Services/MultiUserAudioQueueService.cs`, `WebAPI/Controllers/AudioQueueController.cs`, `WebAPI/Controllers/TtsController.cs`, empty files `WebAPI/Controllers/AudioController.cs`, `WebAPI/Services/AudioCacheService.cs`, `WebAPI/Services/Interfaces/IAudioCacheService.cs`, `WebAPI/Program.cs`, `tests/WebAPI.Tests/`.

## Design (decided by lead)
- Provider: **Azure AI Speech** REST API (free F0 tier), plain `HttpClient` via `IHttpClientFactory`, no new SDK package. Put it behind a small interface so tests can fake it.
- Config: existing `AzureTts:Key` and `AzureTts:Region`; voice per language configurable under `AzureTts:Voices` with defaults for vi, en, zh, ko, ja, fr (neural voices). Key comes from user-secrets / env var only. Escape text safely into SSML. Set a request timeout.
- Output MP3, cached on disk under `wwwroot/audio/`. File name must change when the text or voice changes (hash). Write atomically (temp file then move), so a failed or cancelled request never leaves a broken file. Make sure generated audio is git-ignored.
- New anonymous endpoint `GET api/audio/{poiId}/{language}`: synthesizes **only the stored translation** of an active POI (never caller-supplied text), returns the MP3 (`audio/mpeg`). 404 when POI/translation is missing; 503 with a Vietnamese message when the key is not configured or the provider fails. Never expose provider error bodies or the key.
- Concurrent requests for the same audio call the provider **once**. Bound provider concurrency. One caller cancelling must not break the others. Failures are not cached.
- `POST api/audioqueue/enqueue` and `GET api/audioqueue/status` keep their routes and authorization. Enqueue uses the same real service (no stub, no fake success); response keeps `audioKey` and `pending`, and may add `audioUrl`. Simplify or delete the old queue class and the empty files if the new service makes them useless.
- `POST api/tts/generate` keeps its current behaviour.

## Scope (files allowed to change)
`WebAPI/**`, `tests/WebAPI.Tests/**`, `.gitignore`. Add no EF migration.

## Out of scope
`WebAdmin/`, `mobile-app/`, `README.md`, `.github/`, `MonitoringController.cs`, `PoiController.cs`.

## Acceptance
- `dotnet build WebAPI/WebAPI.csproj`: 0 warning, 0 error.
- `dotnet test tests/WebAPI.Tests`: all pass, with new tests using a fake provider / fake `HttpMessageHandler` (no network): cache hit, text change, concurrent requests, missing key, provider failure, 404, SSML escaping, auth on queue endpoints unchanged.
- No secret in the diff.

## Report
Follow `AGENTS.md`. Do not commit if the sandbox denies it; the lead commits.
