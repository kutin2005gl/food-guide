## Report: 45-readme-refresh

- **Summary** — Refreshed the English README in place, added five technical highlights, and included the Vĩnh Khánh Tour screenshot. No commit was created.
- **Files changed** — [README.md](D:/DoAnTMAT/feature_update/wt-codex-readme2/README.md) and [app-tour.png](D:/DoAnTMAT/feature_update/wt-codex-readme2/docs/images/screenshots/app-tour.png).
- **Verified against source** — MP3 playback and device TTS fallback, Android and iOS background tracking, offline POI and tour caches, OSRM walking routes and map retry, queued analytics, translation rules, API behavior, and the Playwright, CI, and unsigned IPA workflows.
- **Commands and results** — The WebAdmin build passed with a NuGet package warning. `dotnet test FoodGuide.Tests.slnx --no-restore` passed all 81 tests after restoring from the local NuGet cache. `git diff --check` passed. All relative links, images, and anchors resolved, the table of contents matched, and the screenshot matched the supplied file byte for byte.
- **Open issues for the lead** — None. Playwright and IPA packaging were reviewed in source. Runtime verification covered the .NET build and tests.