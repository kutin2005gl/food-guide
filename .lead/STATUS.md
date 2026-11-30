# Lead status

Phase: 0 (đang chạy)
Cập nhật: 2026-11-30

## Tasks
| ID | Roadmap | Task | Agent | Model | Status | Branch |
|---|---|---|---|---|---|---|
| 00 | 0.1 | Commit/stash UI dở, tạo `main` | Lead | – | xong (PR #1) | `feat/dashboard-redesign` |
| 01 | 0.2 | Untrack DB + ngrok.exe, seed languages | Codex | gpt-6.2-sol (medium) | đang review | `codex/untrack-db-ngrok` |
| 02 | 0.3 | Xoá Counter/Weather | Codex | gpt-6.2-sol (low) | xong, chờ PR | `codex/remove-template-pages` |
| 03 | 0.4 | URL hard-code → config | Codex | gpt-6.2-sol (high) | đã giao | `codex/config-urls` |

01, 02, 03 có scope không trùng file nên chạy song song. README cập nhật sau khi merge cả ba (chưa giao).

## Smoke test (2026-11-30)
- Codex CLI 0.171.0: OK. Default trong config: `gpt-6.2-sol`, reasoning `high`.
- agy 1.5.20: OK, headless ghi được stdout ra file (`agy_test.txt` 30 bytes). Gọi bằng `%LOCALAPPDATA%\agy\bin\agy.exe` (PATH của session cũ).
- `codex exec --full-auto` **không còn tồn tại** ở 0.171.0 (CLAUDE.md đã cũ).

## Lệnh giao việc
- Codex: `codex exec -m <model> -s workspace-write -c sandbox_workspace_write.network_access=true --add-dir <repo>/.git -C <worktree> -o <repo>/.lead/reports/<NN>-<slug>.md "Read .lead/tasks/<NN>-<slug>.md and do it. Follow AGENTS.md."` (kiểm tra quyền commit ở task đầu tiên).
- agy: `agy --model <slug> --mode accept-edits -p "<brief>"` trong worktree (chưa thử sửa file).

## Baseline môi trường
- SDK: 8.0.428, 9.0.319, 10.0.201.
- WebAPI build: 0 error; warning NU1903 (`SQLitePCLRaw.lib.e_sqlite3` 2.1.10) → task 1.5.
- WebAdmin build: 0 error; warning NU1510 (`Microsoft.Extensions.Http`).
- MAUI Windows: 0 error, 15 warning. Build ở đường dẫn quá dài thì lỗi MSB3030.
- MAUI Android: **không build được**, máy không có Android SDK (XA5300).
- Chưa có test project.
- WebAPI và WebAdmin đang chạy từ folder này (khoá file trong `bin/`), nên build kiểm tra ở bản copy/worktree.

## Rủi ro khi merge task 01
Merge commit `git rm --cached` vào checkout chính sẽ xoá file DB trên đĩa (hoặc git từ chối merge vì DB đang modified). Quy trình, chỉ làm khi owner đồng ý:
1. Tắt WebAPI. 2. Copy `FoodGuide.db*` ra `D:\DoAnTMAT\backup-db-<ngày>\`. 3. Trả 3 file DB về bản committed. 4. Merge. 5. Copy bản backup về. 6. Kiểm tra số POI/ngôn ngữ/tour.

DB và `ngrok.exe` vẫn nằm trong git history; xử lý tuỳ câu trả lời về repo mới.

## Git workflow (owner yêu cầu 2026-11-30)
- Mỗi task một branch từ `develop`, PR vào `develop` trên `kutin2005gl/food-guide` (remote `foodguide`). Lead review rồi merge PR.
- `develop`/`main` bắt đầu từ commit import `07961d6`, không có DB và `ngrok.exe`. History cũ còn ở branch local `legacy/main`, `ui-redesign`.
- Codex sandbox không `git commit` được (`index.lock` bị từ chối) → lead commit sau khi review.
- DB đã backup: `D:\DoAnTMATackup-db-2026-11-30\FoodGuide.db` (integrity ok).

## Decisions
- Source of truth: `D:\DoAnTMAT\feature_update\ThuyetMinhAmThuc`.
- Commit UI không kèm file DB.

## Owner đã trả lời (2026-11-30)
- Model: Codex `gpt-6.2-sol`, agy `gemini-4-hydrogen`; lead chọn effort. agy: task nhỏ, mỗi task một session mới.
- UI: owner giao lead quyết. Lead chọn giữ hướng hiện tại (dark mặc định + light toggle) và làm tiếp ở Phase 3; sẽ gửi screenshot ở Phase 3.
- Đồ án hiện là cá nhân.
- Không deploy; chạy local là đủ → bỏ task 4.3.
- Audio queue (2.4): làm TTS thật (một số máy không hỗ trợ TTS). Ưu tiên engine miễn phí; engine tốn tiền phải hỏi owner.
- Quy trình DB khi merge task 01: lead tự quyết → thực hiện có backup.

- GitHub: owner yêu cầu repo mới private → đã tạo `kutin2005gl/food-guide` (trống). Đã push `main` + `develop` với history sạch. Repo cũ giữ nguyên.

## Questions for owner
- Git history có commit của `minh2255`; cần biết phần của người đó trước khi viết CV.
