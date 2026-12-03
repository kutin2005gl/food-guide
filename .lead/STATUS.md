# Lead status

Phase: 3 (redesign UI) — chờ owner chọn visual direction
Cập nhật: 2026-12-01

## Tasks
| ID | Roadmap | Task | Agent | Model | Status | Branch / PR |
|---|---|---|---|---|---|---|
| 00 | 0.1 | Commit UI dở, tạo base | Lead | – | xong, PR #1 (UI), #2 (docs) | `feat/dashboard-redesign` |
| 01 | 0.2 | Untrack DB + ngrok.exe, seed languages | Codex | gpt-6.2-sol (medium) | xong, PR #3 | `codex/untrack-db-ngrok` |
| 02 | 0.3 | Xoá Counter/Weather | Codex | gpt-6.2-sol (low) | xong, PR #4 | `codex/remove-template-pages` |
| 03 | 0.4 | URL hard-code → config | Codex | gpt-6.2-sol (high) | xong, PR #5 | `codex/config-urls` |
| 04 | 0.x | Cập nhật README | agy | gemini-4-hydrogen-medium | xong, PR #6 | `agy/readme-phase0` |
| 05 | env | Android SDK + emulator, build + chạy app | Lead | – | xong (report 05) | `lead/android-env` |
| 06 | 1.4, 1.5, 2.1 | Test project, vá SQLite, CORS theo config | Codex | gpt-6.2-sol (high) | xong (report 06) | `codex/tests-hardening` |
| 07 | 1.1–1.3 | JWT, role, register/seed, WebAdmin gửi token | Codex | gpt-6.2-sol (xhigh) | xong (report 07) | `codex/jwt-auth` |
| 08 | docs | README: auth, user-secrets, test | agy | gemini-4-hydrogen-medium | xong (report 08) | `agy/readme-auth` |
| 09 | env | Test app Android với API mới | Lead | – | xong (report 09) | `lead/android-api-test` |
| 10 | 2.3 | Quét QR ghi thừa 2 event | Lead | – | xong (report 10) | `lead/qr-double-events` |
| 11 | 2.2 | GitHub Actions build + test, badge | Lead | – | xong (report 11) | `lead/ci-workflow` |
| 12 | 2.4 | TTS thật phía server (Azure Speech) | Codex | gpt-6.2-sol (high) | xong (report 12), chưa thử với key Azure thật | `codex/server-tts` |
| 13 | 2.1 | Test CRUD POI, validate toạ độ | Lead | – | xong (report 13) | `lead/poi-validation` |
| 14 | fix | Bug app Android: deep link, thẻ ngôn ngữ, dịch thiếu, TTS lỗi | Lead | – | xong, PR #21 (report 14) | `lead/android-bugfix` |
| 22 | P3 | Bỏ dark mode WebAdmin, chỉ light | Lead | – | xong, PR #34 | – |
| 23 | P3 | Fix Tour response vòng tham chiếu + test | Codex | gpt-6.2-sol (high) | xong, PR #35 (71 test) | – |
| 24 | P3 A1 | App MAUI: bản đồ trên, tem Đang thuyết minh + Dừng | agy + lead | gemini-4-hydrogen-medium | xong, PR #36 | – |
| 24b | fix | Trang đăng nhập không hiện menu | Lead | – | xong, PR #37 | – |
| 25 | P3 T1 | Playwright video + WCAG + responsive (vòng 2: 1 video TONG-HOP, slowMo) | Codex | gpt-6.2-sol (medium) | xong, PR #39 (31/31 pass, fix bản đồ xác nhận) | – |
| 26 | P3 A2 | Test app trên emulator (screenrecord) | Codex | gpt-6.2-sol (high) | đang chạy (2026-12-03), log `../codex-26.log` | `codex/a2-emulator` (`../wt-codex-a2-emulator`) |
| 27 | fix | Bản đồ POI laptop trống sau lưu/Thử lại (refit Leaflet) | Lead | – | xong, PR #38 | – |
| 28 | P3 | README: UI sáng, banner thuyết minh, khung 4 ảnh | Codex → Claude Code (28b ảnh web) | gpt-6.2-sol (medium); 28b: claude-opus-5-5 | text xong; 28b chụp 2 ảnh web đang chạy (log `../claude-28b.log`); chờ 2 ảnh app từ A2 rồi PR | `codex/readme` (`../wt-agy-readme`) |
| 40 | fix | Nền bản đồ trắng: tile OSM .org không vào được → `tile.openstreetmap.de` (CARTO cần API key, đã bỏ) | Lead | – | xong, PR #40 | – |
| 29 | P3 | CI xuất IPA iOS không ký (owner ký bằng eSign/Sideloadly) | Codex | gpt-6.2-sol (high) | đang chạy, log `../codex-29.log` | `codex/ios-ipa` (`../wt-codex-ios-ipa`) |

## Git workflow (owner yêu cầu)
- Mỗi task một branch từ `develop`, PR vào `develop` trên `kutin2005gl/food-guide` (private, remote `foodguide`). Lead review rồi merge (`gh pr merge --merge`). Không push thẳng `develop`/`main`.
- `main` = commit import `07961d6` (không có DB, `ngrok.exe`). Local chỉ có `main`, `develop` và nhánh task đang làm; remote duy nhất là `foodguide`.
- Dọn folder 2026-11-30: đã xoá các bản copy cũ và nhánh cũ; bản lưu ở `D:\DoAnTMAT\tham-khao` (xem `DOC-TRUOC.md`).

## Đang làm / bước tiếp theo (cập nhật 2026-12-03 đêm)
1. #38 (fix bản đồ) và #39 (T1 Playwright) ĐÃ MERGE. Lead chạy lại T1: 31/31 pass, không còn annotation "needs Căn giữa". Máy lead cần `npx playwright install chromium` (đã cài).
2. A2 (brief 26) đang chạy: Codex gpt-6.2-sol high, `--add-dir D:/Android --add-dir ../tmp-a2`, report `.lead/reports/26-a2-emulator-test.md`. Brief thêm: nộp `app-map.png`, `app-narrating.png` trong `.lead/evidence/a2/`. Xong: review report + video, tắt process còn sót (của task), xoá `../tmp-a2`.
3. 28b đang chạy: Claude Code Opus 5.5 (owner cho dùng Opus 2026-12-03) chụp `admin-pois-laptop.png`/`admin-pois-phone.png` bằng spec `@readme` (viewport, không full-page) trong `../wt-agy-readme`. Xong: review ảnh + diff, rồi chép 2 ảnh app từ A2 vào `docs/images/screenshots/`, push `codex/readme`, PR, CI xanh thì merge.
4. Sau đó: commit STATUS qua PR nhỏ (`lead/status`).
5. #40 merge (tile OSM Germany). Ảnh README phải chụp với tile THẬT (spec `@readme` bỏ mock tile) → giao 28b vòng 2 sau khi vòng 1 xong. Ảnh app từ A2 dùng build trước #40 (nền trắng) → chụp lại 2 ảnh app sau, khi rảnh emulator.
6. Task 29 (iOS IPA): owner chốt 2026-12-03 có eSign/Sideloadly để tự ký → CI chỉ build IPA không ký, workflow chạy tay (`workflow_dispatch`) + tag `v*`, KHÔNG chạy mỗi PR (repo private: phút macOS x10). Xong: lead review, push, chạy workflow, lấy artifact.
- Đề xuất sau: app phát MP3 server (Azure) khi TTS máy lỗi -7/thiếu giọng.
- Worker mới: Claude Code CLI (owner đồng ý 2026-12-03; prompt phải nói rõ là WORKER, bỏ qua vai lead trong CLAUDE.md; cấp `--allowedTools` hẹp): `claude -p --model claude-sonnet-5-5 --permission-mode acceptEdits "..." < /dev/null > ../claude-NN.log`, worktree + branch `claude/<slug>`, dùng chung quota Claude với lead. Đề xuất task thử: 28 (chụp 4 ảnh README + hoàn tất).
- Chọn model/effort theo việc (owner nhắc): Codex gpt-6.2-sol medium = test/backend rõ ràng, high = bug khó/auth/refactor/A2 emulator; Claude Code Sonnet 5.5 = docs/README/ảnh/UI, Opus 5.5 chỉ việc khó cắt ngang. Không low, không Haiku. Ghi model+effort+lý do vào brief/STATUS/report.
- agy hết quota Antigravity Starter tới ~2026-12-09 (gói Plus không tăng quota) → owner chốt giao mọi việc cho Codex tới lúc đó.
- Quy tắc owner mới: mỗi task test chỉ nộp 1 video tổng hợp (`.lead/evidence/<task>/TONG-HOP.*`); khi nói về worker gọi tên như đồng nghiệp, không gọi "nó".
- Review video T1 vòng 1: bản đồ laptop trống sau lưu/Thử lại (fix #38); video quá nhanh, 800x500 (vòng 2 sửa); tile bản đồ mock (đúng ý).
- Nhánh remote `foodguide/lead/wave2` còn 1 commit STATUS chưa merge (1ee831a, có vẻ đã bị #33 thay thế) — chưa xoá, cần owner đồng ý nếu muốn xoá.
- Backlog: trang Tour không có cache offline.

## Phase 3: kế hoạch đã chốt (2026-12-02)
- Hướng visual: HYBRID A+C (owner giao lead quyết). Từ C: bố cục có bản đồ/tour, xanh lá lạnh `#00704a`, chữ mono cho toạ độ/số liệu, app khách bản đồ ở trên. Từ A: viền đậm, tiêu đề đậm, nhãn trạng thái kiểu tem, nền sáng ấm hơn C. ~~Giữ dark mode + toggle~~ -> CHỈ LIGHT (owner chốt 2026-12-03). Mockup: artifact ở trên (không dựng thêm mockup hybrid; agy tự dựng theo DESIGN.md).
- App tự phát TTS khi vào bán kính POI (MainPage.xaml.cs ~600-750); màn app phải hiện "Đang thuyết minh" + nút Dừng; nút nghe tay chỉ phụ.
- Quota: Claude của owner gần hết (80% tuần, owner không reset free) -> lead CHỈ điều phối: brief ngắn, review `diff --stat` + build + CI, không đọc lại toàn bộ file. Gemini là gói Plus (không phải Pro) -> task agy nhỏ. Codex Plus còn ~97% tuần, effort thấp.
- Owner xem video/ảnh trong `.lead/evidence/` thay lead; lead chỉ báo kết quả test của worker.
- Tối đa 3 worker song song, chỉ 1 task dùng emulator.
- Thứ tự: Đợt 0 (D1 agy nghiên cứu khu ẩm thực thật quanh Vĩnh Khánh Q4: 6-8 quán, GPS, radius, mô tả, thuyết minh vi, ghi nguồn vào `.lead/research/poi-data.md`, KHÔNG lấy ảnh, đánh dấu đã/chưa kiểm chứng; D2 Codex seed + dịch 5 ngôn ngữ + script cập nhật DB thật có backup, không xoá dữ liệu) -> Đợt 1 (U1 agy: tokens, font, layout, nav tiếng Việt, dark/light, loading/empty/error; lead viết DESIGN.md trước) -> Đợt 2 (U2 POI+bản đồ, U3 Tour+QR, U4 Thống kê/Giám sát/Tài khoản, T1 Codex Playwright video+WCAG+responsive) -> Đợt 3 (A1 agy app MAUI, A2 Codex test emulator).
- Tiến độ 2026-12-02: PR #22,#23 (D1 xong: 7 quán, toạ độ ước lượng chưa kiểm chứng, cần chốt bằng geocode),#24 (DESIGN.md) đã merge. D2 (Codex `codex/seed-db`, worktree `../wt-codex-seed-db`) đang chạy. Tiếp: U1 agy sau D2.

## Web đang chạy cho owner (2026-12-01, lead mở)
- Database thật: API http://localhost:5200 (`D:\DoAnTMAT
unpi-new`, cwd `WebAPI/` của folder chính), dashboard http://localhost:5210 (`D:\DoAnTMAT
undmin`). Không tự tắt khi owner đang xem.
- Database thật đã được migrate lên bản JWT; thêm user Admin `quantri` (mật khẩu đã đưa owner, không lưu trong repo). 3 user cũ giữ nguyên.
- Backup trước migrate: `D:\DoAnTMAT	ham-khao\databaseackup-2026-12-01\FoodGuide.db`.

## Đăng nhập dev (từ task 07)
- Database mới: đặt password admin bằng `dotnet user-secrets set "SeedAdmin:Password" "<password>" --project WebAPI/WebAPI.csproj`. Database cũ giữ nguyên user.

## Database
- Folder chính đã ở `develop`; `WebAPI/FoodGuide.db*` vẫn còn trên đĩa, không còn được git track (đã kiểm tra: 4 POI, 24 translations, 2 tours, 6 languages, 3 users).
- Backup: `D:\DoAnTMAT\tham-khao\database`.
- API 5001 (DB tạm), proxy 5000, dashboard 5110 đang chạy từ một session Claude khác; không tự tắt (hỏi owner nếu cần cổng 5000/5110).

## Kiểm chứng Phase 0 (2026-11-30)
- Clean clone `develop`: WebAPI, WebAdmin, MAUI Windows build 0 error (warning bằng baseline); DB mới có 3 POI, 6 ngôn ngữ; không có file DB/`ngrok.exe` trong git.

## Công cụ
- Codex: `codex exec -m gpt-6.2-sol -c model_reasoning_effort=<e> -s workspace-write -c sandbox_workspace_write.network_access=true -C <worktree> -o <repo>/.lead/reports/<NN>-<slug>.md "..." < /dev/null`. Sandbox không cho `git commit` → lead commit.
- agy: `%LOCALAPPDATA%\agy\bin\agy.exe --model gemini-4-hydrogen-<e> --mode accept-edits -p "..." < /dev/null > report`, chạy trong worktree. Task nhỏ, mỗi task một session mới. Headless tự chặn lệnh shell (task 04 mất report) → brief phải ghi "không chạy lệnh shell, lead tự kiểm tra", hoặc thêm allow-rule hẹp.
- Không để shell đứng trong worktree sắp xoá (Windows khoá folder).

## Baseline môi trường
- WebAPI: 0 error, 0 warning. Test: `dotnet test tests/WebAPI.Tests` (33 pass).
- WebAdmin: 0 error; NU1510.
- MAUI Windows: 0 error, 15 warning. Đường dẫn quá dài → MSB3030.
- MAUI Android: 0 error, 25 warning (lệnh chạy: report 05). AVD `foodguide_api35`. RAM 7.8 GB, thiếu RAM khi chạy emulator.
- Máy không resolve được `tile.openstreetmap.org` (tile bản đồ trống).
- App owner đang chạy từ folder chính trên port 5000/5110; worker dùng port 58xx và DB tạm.

## Owner đã trả lời
- Lead toàn quyền quyết định, chỉ hỏi trước hành động nguy hiểm. Nhánh đã merge thì xoá (local + `foodguide`), chỉ giữ `main` và `develop`.
- Model: Codex `gpt-6.2-sol`, agy `gemini-4-hydrogen`; lead chọn effort.
- UI: CHỈ GIAO DIỆN SÁNG, bỏ nút chuyển sáng/tối (owner chốt 2026-12-03; ghi đè quyết định cũ "dark mặc định + light toggle"). Owner đã duyệt giao diện WebAdmin mới U1-U4.
- Đồ án cá nhân, owner làm lại một mình. Không deploy (bỏ 4.3), chạy local là đủ.
- Audio queue (2.4): làm TTS thật; ưu tiên miễn phí, tốn tiền phải hỏi.
- Database: lead tự quyết, có backup.
- Repo mới private; mỗi task một PR vào `develop`.
- Android: phương án A (JDK 17, SDK, emulator, chấp nhận license), cài vào `D:\Android`.
- Auto-compact 250k (`D:\DoAnTMAT\.claude\settings.local.json`).

## Questions for owner
- (không có) — Azure key đã có trong user-secrets, đã thử TTS thật vi/en OK, cache MP3 chạy (2026-12-03).

## Tiến độ Phase 3 (cập nhật 2026-12-02 đêm)
- Quy tắc owner: effort worker từ medium trở lên (không low); research chỉ để local (`.lead/research/*` bị ignore, trừ poi-data.md); chỉ merge khi CI xanh hẳn; agy headless cần `--settings '{"permissions":{"allow":["read_file(**)","read_file(*)","list_dir(**)","grep_search(**)","find_by_name(**)"]}}'`; DESIGN.md bị git-exclude cục bộ nhưng đã `add -f` vào repo; chạy worker từ trong worktree (cd + kiểm tra pwd).
- XONG/merge: #22-#27 (docs, D1 research, DESIGN, U1 khung UI, D2 seed 7 POI Vĩnh Khánh + updater), #28 U2 (POI/bản đồ/dịch/audio), #29 U3 (Tour/QR), #30 U4 (Tổng quan/Thống kê/Giám sát/Tài khoản/Đăng nhập), #31 T0 (68 test, coverage 96.3%, CI in coverage). R1 market research xong (local `.lead/research/market.md`).
- CHƯA LÀM (thứ tự): (1) chạy `tools/update-real-db` lên DB thật `WebAPI/FoodGuide.db`: dry-run rồi `--apply` (tự backup), sửa POI id 6 lat 160; (2) fix bug Tour: tạo/sửa Tour lưu được nhưng serialize response lỗi vòng tham chiếu (Codex, kèm test success-path); (3) T1 Codex Playwright: video + WCAG + responsive WebAdmin, lưu `.lead/evidence/`; (4) A1 agy app MAUI (bản đồ trên, tự TTS + "Đang thuyết minh" + Dừng); (5) A2 Codex test emulator (screenrecord); (6) README ảnh chính + docs.
- Preview: WebAdmin develop http://localhost:5310 -> API http://localhost:5200 (API chạy từ `D:\DoAnTMAT\run\api-new` ở Development, DB thật, build cũ chưa có D2). 5110/5210 đang tắt; khi owner duyệt UI thì restart dashboard 5210 từ develop.
- Folder Windows khoá, xoá sau reboot: `../wt-codex-seed-db`, `../wt-lead-android-bugfix`, các `../wt-agy-*` cũ.
- DB thật đã cập nhật 2026-12-03 bằng `tools/update-real-db --apply` (backup trong WebAPI/ + `tham-khao/database/backup-2026-12-03`), sửa POI 6, còn 11 POI.
