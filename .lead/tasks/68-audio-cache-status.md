# Task 68: Real audio cache status on /audio

Worker: Claude Sonnet 5.5 (backend + small UI, clear scope).

## Goal
The /audio page shows "Nghe được" when a narration script exists, but nobody can tell whether the server MP3 (Azure TTS cache) already exists. Add a read-only endpoint and show the real state.

## Context (read first)
- `WebAPI/Services/AudioCacheService.cs`, `Services/Interfaces/IAudioCacheService.cs`: the cache key is SHA256 of [locale, voice, text]; the file is `wwwroot/audio/tts-cache/.{key}.mp3`.
- `WebAPI/Controllers/AudioController.cs`, `AudioQueueController.cs`, `PoiController.cs` (Staff scope: `p.Id == scope || p.ParentPoiId == scope`).
- `WebAdmin/Components/Pages/AudioManagement.razor`, `Components/Shared/ContentBrowser.razor`, `ContentModels.cs`.
- `.lead/reports/61-content-audio-pages.md` (open issue "Trạng thái audio").

## Scope (files allowed to change)
- `IAudioCacheService` + `AudioCacheService`: add a method that computes the key and checks the file **without generating anything and without calling Azure** (e.g. `CachedAudio? TryGetCached(string text, string language)` or a status enum: Cached / NotCached / NotConfigured / TooLong). Refactor the key/voice computation into one private helper shared with `GetOrCreateAsync`.
- New endpoint, e.g. `GET /api/Audio/status?poiIds=1,2,3` (Admin + Staff; Staff only gets POIs in their scope, others are dropped or 403). Returns per POI per language: `{ poiId, language, state }`. One query for translations; no TTS calls.
- `AudioManagement.razor` (+ `.css`, `ContentModels.cs` if needed): show the server state per language: "Đã có MP3" / "Chưa tạo MP3" / "Chỉ giọng máy" (provider not configured) next to the existing states; the "Nghe được" filter keeps its meaning. After "Tạo lại" succeeds, refresh the state.
- Tests: `tests/WebAPI.Tests/` new tests (cached vs not cached using a temp file in the cache dir, Staff scope, no provider calls); e2e: extend `tests/e2e/specs/content.spec.ts` minimally.
- `.lead/reports/68-audio-cache-status.md`.

## Out of scope
- No Azure calls, no new packages, no migration, no change to the MAUI app or to existing endpoints' contracts.
- Do not touch other pages.

## Acceptance
- `dotnet build FoodGuide.Tests.slnx` 0 errors 0 warnings; `dotnet test FoodGuide.Tests.slnx` all pass.
- e2e: from `tests/e2e`, run with env `CI=1` and `AzureTts__Key=dummy`: `npm test -- --grep-invert @readme` all pass (ports 5841-5843 must be free; if busy wait, never kill processes). `npm ci` is already done.
- Vietnamese UI text, WCAG AA (axe in e2e stays green).

## Report
Markdown in `.lead/reports/68-audio-cache-status.md`: summary, files changed, commands + results, open issues. Do not git commit.
