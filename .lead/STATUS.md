# Lead status

Phase: 1 (security) đang làm; owner đã cho quyền ngày 2026-11-30
Cập nhật: 2026-11-30

## Tasks
| ID | Roadmap | Task | Agent | Model | Status | Branch / PR |
|---|---|---|---|---|---|---|
| 00 | 0.1 | Commit UI dở, tạo base | Lead | – | xong, PR #1 (UI), #2 (docs) | `feat/dashboard-redesign` |
| 01 | 0.2 | Untrack DB + ngrok.exe, seed languages | Codex | gpt-6.2-sol (medium) | xong, PR #3 | `codex/untrack-db-ngrok` |
| 02 | 0.3 | Xoá Counter/Weather | Codex | gpt-6.2-sol (low) | xong, PR #4 | `codex/remove-template-pages` |
| 03 | 0.4 | URL hard-code → config | Codex | gpt-6.2-sol (high) | xong, PR #5 | `codex/config-urls` |
| 04 | 0.x | Cập nhật README | agy | gemini-4-hydrogen-medium | xong, PR #6 | `agy/readme-phase0` |
| 05 | env | Android SDK + emulator, build + chạy app | Lead | – | xong (report 05) | `lead/android-env` |
| 06 | 1.4, 1.5, 2.1 | Test project, vá SQLite, CORS theo config | Codex | gpt-6.2-sol (high) | đang làm | `codex/tests-hardening` |
| 07 | 1.1–1.3 | JWT, role, register/seed, WebAdmin gửi token | Codex | gpt-6.2-sol (xhigh) | sau 06 | – |

## Git workflow (owner yêu cầu)
- Mỗi task một branch từ `develop`, PR vào `develop` trên `kutin2005gl/food-guide` (private, remote `foodguide`). Lead review rồi merge (`gh pr merge --merge`). Không push thẳng `develop`/`main`.
- `main` = commit import `07961d6` (không có DB, `ngrok.exe`). History cũ: branch local `legacy/main`, `ui-redesign`; repo cũ `origin` không đụng.
- `legacy/main` có thêm commit local `68a3d54` (brief 04 commit nhầm, đã cherry-pick sang branch đúng). Không cần sửa.

## Đang làm / bước tiếp theo
- Task 06 → review → merge, rồi viết brief 07 (API và WebAdmin chung một PR để `develop` không bị gãy).

## Database
- Folder chính đã ở `develop`; `WebAPI/FoodGuide.db*` vẫn còn trên đĩa, không còn được git track (đã kiểm tra: 4 POI, 24 translations, 2 tours, 6 languages, 3 users).
- Checkout `legacy/main` / `ui-redesign` sẽ đụng file DB → backup trước.
- Backup: `D:\DoAnTMATackup-db-2026-11-30\` (có `raw-before-switch\`).
- API 5001 (DB tạm), proxy 5000, dashboard 5110 đang chạy từ một session Claude khác; không tự tắt.

## Kiểm chứng Phase 0 (2026-11-30)
- Clean clone `develop`: WebAPI, WebAdmin, MAUI Windows build 0 error (warning bằng baseline); DB mới có 3 POI, 6 ngôn ngữ; không có file DB/`ngrok.exe` trong git.

## Công cụ
- Codex: `codex exec -m gpt-6.2-sol -c model_reasoning_effort=<e> -s workspace-write -c sandbox_workspace_write.network_access=true -C <worktree> -o <repo>/.lead/reports/<NN>-<slug>.md "..." < /dev/null`. Sandbox không cho `git commit` → lead commit.
- agy: `%LOCALAPPDATA%\agy\bin\agy.exe --model gemini-4-hydrogen-<e> --mode accept-edits -p "..." < /dev/null > report`, chạy trong worktree. Task nhỏ, mỗi task một session mới. Headless tự chặn lệnh shell (task 04 mất report) → brief phải ghi "không chạy lệnh shell, lead tự kiểm tra", hoặc thêm allow-rule hẹp.
- Không để shell đứng trong worktree sắp xoá (Windows khoá folder).

## Baseline môi trường
- WebAPI: 0 error; NU1903 (`SQLitePCLRaw.lib.e_sqlite3` 2.1.10) → task 1.5.
- WebAdmin: 0 error; NU1510.
- MAUI Windows: 0 error, 15 warning. Đường dẫn quá dài → MSB3030.
- MAUI Android: 0 error, 25 warning (lệnh chạy: report 05). AVD `foodguide_api35`. RAM 7.8 GB, thiếu RAM khi chạy emulator.
- Máy không resolve được `tile.openstreetmap.org` (tile bản đồ trống).
- Chưa có test project.
- App owner đang chạy từ folder chính trên port 5000/5110; worker dùng port 58xx và DB tạm.

## Owner đã trả lời
- Lead toàn quyền quyết định, chỉ hỏi trước hành động nguy hiểm. Nhánh đã merge thì xoá (local + `foodguide`), chỉ giữ `main` và `develop`.
- Model: Codex `gpt-6.2-sol`, agy `gemini-4-hydrogen`; lead chọn effort.
- UI: lead quyết → giữ hướng dark mặc định + light toggle, hoàn thiện ở Phase 3, gửi screenshot.
- Đồ án hiện là cá nhân. Không deploy (bỏ 4.3), chạy local là đủ.
- Audio queue (2.4): làm TTS thật; ưu tiên miễn phí, tốn tiền phải hỏi.
- Database: lead tự quyết, có backup.
- Repo mới private; mỗi task một PR vào `develop`.
- Android: phương án A (JDK 17, SDK, emulator, chấp nhận license), cài vào `D:\Android`.
- Auto-compact 250k (`D:\DoAnTMAT\.claude\settings.local.json`).

## Questions for owner
- Xoá 3 nhánh local chưa merge `legacy/main`, `ui-redesign`, `feature/update`? (giữ history cũ; đang giữ lại)
- Git history cũ có commit của `minh2255`; cần biết phần của người đó trước khi viết CV / ghi công trong README.
