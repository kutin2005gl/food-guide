# Task 53b — Build and verify task 53 (nearest tours) on the Android emulator

Worker: Claude Code `claude-sonnet-5-5` (effort high). You are a WORKER, ignore the tech-lead role in CLAUDE.md.
Worktree `D:/DoAnTMAT/feature_update/wt-codex-nearest-tours` (branch `codex/nearest-tours`). Codex wrote the code (uncommitted); its sandbox blocked restore/builds. The lead already ran: WebAPI build 0 warnings, `dotnet test FoodGuide.Tests.slnx` 103/103 pass.

## Read first
`.lead/tasks/53-nearest-tours.md`, `.lead/reports/53-nearest-tours.md`. Reuse the exact setup from the previous run: `D:/DoAnTMAT/feature_update/ThuyetMinhAmThuc/.lead/reports/` has no copy, so read it from git: `git show foodguide/develop:.lead/reports/52b-verify-emulator.md` (SDK pin via temporary global.json, `-p:AndroidSdkDirectory`, `-p:JavaSdkDirectory`, `-p:ApiBaseUrl=http://10.0.2.2:5853`, temp API port 5853 with a temp DB copy, `AzureTts__Key=dummy`, `geo fix` loop).

## Do
1. Android build 0 errors, warnings ≤ 11 (develop baseline). Fix compile errors in task 53 files only.
2. Temp DB: make sure it has at least 3 active tours at different distances from Vĩnh Khánh (10.7605, 106.7040): one in HCM (near), one ~100 km away (region, e.g. Vũng Tàu area 10.35,107.08), one far (e.g. Hà Nội 21.03,105.85). Create the extra tours/POIs through the API with the admin token or directly in the TEMP DB only.
3. ONE video `D:/DoAnTMAT/evidence/53/TONG-HOP.mp4` (screenrecord, join with ffmpeg), in order:
   a. Location granted at Vĩnh Khánh → Tour tab shows "Gần bạn" / "Tỉnh lân cận" / "Nơi khác" with distances, ordered nearest first.
   b. Switch app language to English → headers translated.
   c. Settings → turn "Dùng vị trí của tôi" off with province Hà Nội chosen → order changes (Hà Nội tour near).
   d. Stop the temp API → reopen Tour tab → cached list shown without distances, no crash.
4. Fix bugs you find (scope `mobile-app/FoodGuideApp/**`, `WebAPI/**`, `tests/**` of task 53). If you change API code, rerun `dotnet test FoodGuide.Tests.slnx`. Same error twice → stop and describe it.
5. Clean up: stop the API, emulator, adb and anything YOU started; delete temp files/global.json. Do NOT git commit/push. Never touch ports 5200/5210, ngrok, the real DB.

## Report `.lead/reports/53b-verify-emulator.md` (in the worktree)
Build counts, scenarios a–d PASS/FAIL with video timestamps, bugs fixed (file + why), open issues.
