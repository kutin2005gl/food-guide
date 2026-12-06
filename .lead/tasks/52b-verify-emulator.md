# Task 52b — Build and verify task 52 on the Android emulator

Worker: Claude Code `claude-sonnet-5-5` (effort high). You are a WORKER, ignore the tech-lead role in CLAUDE.md.
Worktree `D:/DoAnTMAT/feature_update/wt-codex-leaflet-autolocation` (branch `codex/leaflet-autolocation`). Codex wrote the code (uncommitted) but its sandbox blocked the Android build and adb.

## Read first
`.lead/tasks/52-leaflet-autolocation.md` (goal, scope, acceptance), `.lead/reports/52-leaflet-autolocation.md` (Codex report), logs in `D:/DoAnTMAT/evidence/52/`. Note: Codex limited continuous tracking to an active tour (new Start/End Tour controls); the lead accepted that.

## Do
1. `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android` → 0 errors. Compare warning count with a build of `foodguide/develop` (use a temporary `git worktree add` under `D:/DoAnTMAT/feature_update/tmp-52-base`, remove it after). Fix compile errors / new warnings in the task 52 files only.
2. Emulator: AVD `foodguide_api35`, SDK `D:/Android`. Start a temporary API from this worktree on port 5852 with a temp SQLite DB copy and env `AzureTts__Key=dummy` (never port 5200/5210, never the real DB `WebAPI/FoodGuide.db` of the main folder). Point the app at it the way earlier tasks did (see `.lead/reports/48-*` or `43*` in the main repo `D:/DoAnTMAT/feature_update/ThuyetMinhAmThuc/.lead/reports/`).
3. Record ONE video `D:/DoAnTMAT/evidence/52/TONG-HOP.mp4` (adb screenrecord, join segments with ffmpeg if available, otherwise number them TONG-HOP-1.mp4..., slow enough to follow) covering, in order:
   a. `pm clear` → first launch → explanation screen → ALLOW → location shown automatically, no GPS switch.
   b. Tap the "OpenStreetMap" attribution on the main map → external browser opens; back → app still on the map. Same on the Tour detail map and the POI info map. No "Leaflet" link visible.
   c. Start/End Tour flow works (narration tracking only during a tour).
   d. `pm clear` → DENY → province picker → pick a province → map centres there; Settings "Dùng vị trí của tôi" toggle; turning it off stops GPS use.
   Set the emulator location with `adb emu geo fix 106.7040 10.7605` (Vĩnh Khánh).
4. Fix any bug you find in the task 52 files (keep scope: `mobile-app/FoodGuideApp/**`). If the same error happens twice, stop and describe it.
5. Clean up: stop the API and any process YOU started, delete temp DB/worktree. Do NOT git commit/push. Do not touch ports 5200/5210, ngrok.

## Report `.lead/reports/52b-verify-emulator.md` (in the worktree)
Build result + warning counts (task vs develop), each scenario a–d PASS/FAIL with timestamp in the video, bugs fixed (file + why), open issues.
