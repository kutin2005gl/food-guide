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
| 26 | P3 A2 | Test app trên emulator (screenrecord) | Codex | gpt-6.2-sol (high) | KHÔNG ĐẠT: app văng khi mở (StaticResource Bg) → task 30; chạy lại A2 sau fix. Report + evidence trong `../wt-codex-a2-emulator` (chưa commit) | `codex/a2-emulator` (`../wt-codex-a2-emulator`) |
| 27 | fix | Bản đồ POI laptop trống sau lưu/Thử lại (refit Leaflet) | Lead | – | xong, PR #38 | – |
| 28 | P3 | README: UI sáng, banner thuyết minh, khung 4 ảnh | Codex → Claude Code (28b ảnh web) | gpt-6.2-sol (medium); 28b: claude-opus-5-5 | text xong; 2 ảnh web XONG (28b Claude Opus + lead bỏ mock tile → bản đồ thật, commit 44b68e2, chưa push); chờ 2 ảnh app từ A2 rồi PR | `codex/readme` (`../wt-agy-readme`) |
| 40 | fix | Nền bản đồ trắng: tile OSM .org không vào được → `tile.openstreetmap.de` (CARTO cần API key, đã bỏ) | Lead | – | xong, PR #40 | – |
| 29 | P3 | CI xuất IPA iOS không ký (owner ký bằng eSign/Sideloadly) | Codex | gpt-6.2-sol (high) | xong, PR #42 (job macOS 9m49s, IPA 16.5 MB; IPA đầu còn lỗi văng app → build lại sau task 30) | – |
| 30 | fix | App MAUI văng khi khởi động: App.xaml không merge Colors/Styles + AppShell tạo trước InitializeComponent | Codex | gpt-6.2-sol (high) | xong, PR #44 (emulator: trang chủ + 7 POI, không crash; ảnh `D:/DoAnTMAT/evidence/30/`) | – |
| 31 | P3 | Logo app (ghim kem + bát đỏ cam + sóng âm, nền #00704a) cho icon + splash | Claude Code | claude-opus-5-5 (thiết kế; owner giao lead chọn) | xong, PR #43 (lead chọn bản A+C; ảnh `D:/DoAnTMAT/evidence/31/`) | – |
| 32 | P3 | Chụp full ảnh mọi màn hình app cho owner thiết kế lại trên Figma (không sửa code) | Codex | gpt-6.2-sol (medium, việc rõ ràng) | xong (không PR): 31 ảnh 1080x2340 @440dpi + README ở `D:/DoAnTMAT/app-screens/`. Ghi chú: PoiDetailPage không có đường vào (chạm POI mở PoiInfoPage); ANR khi mở nguội + khi nhập bán kính lần đầu → backlog | – |
| 33 | P4 | PRD (`docs/PRD.md`) + vẽ lại sơ đồ bằng Mermaid (`docs/diagrams.md`), thay 4 PNG cũ từ dự án cũ | Claude Code | claude-opus-5-5 (phải đọc code cho khớp) | xong, PR #45 (ảnh render `D:/DoAnTMAT/evidence/33/`). Report nêu bug ngoài scope: geofence chồng nhau, iOS chỉ "khi dùng app", popup QR Mạnh/Yếu ngẫu nhiên, bán kính Cài đặt vô tác dụng, app_open đếm 2 lần, listen luôn 10s, README mục 6/13 cũ; 5 câu hỏi owner ở PRD mục 9 | – |
| 34 | P4 | App: chạy nền iOS/Android (owner: CÓ), bỏ popup QR Mạnh/Yếu (lead quyết), bán kính Cài đặt có tác dụng (theo quán / tuỳ chỉnh), app_open 1 lần, listen thời lượng thật, giảm ANR | Codex | gpt-6.2-sol (high, chạy nền + nhiều chỗ MainPage) | xong, PR #48 merged 2026-12-04. Chưa kiểm: popup QR sai, chạy nền iOS thật; analytics không retry (backlog). Evidence `D:/DoAnTMAT/evidence/34/` | `codex/app-behavior` (`../wt-codex-app-behavior`) |
| 36 | P4 | Bản đồ lộ trình Tour (OSRM foot, fallback đường thẳng, marker đánh số, quãng đường/thời gian) | Claude Code | claude-opus-5-5 (UI Leaflet) | XONG — PR #46 merged 2026-12-03 (evidence `D:/DoAnTMAT/evidence/36/`) | `claude/tour-route` (`../wt-claude-tour-route`) |
| 35 | P4 | MP3 Azure: SERVER ĐÃ CÓ SẴN (`AudioCacheService` + `AzureSpeechProvider`, `GET /api/Audio/{poiId}/{lang}` tạo + cache MP3; key ở user-secrets `AzureTts:Key`, region eastasia; kiểm 2026-12-03: 200 audio/mpeg 161 KB). Codex dừng vì brief sai tên file → huỷ. CÒN LÀM: app phát MP3 từ endpoint này, lỗi/timeout → TTS máy (giao SAU task 34, đụng MainPage) | Codex | – | đổi phạm vi: chỉ phần app | – |
| 37 | P4 | README mục 6/13 + sơ đồ kiến trúc trùng + rà PRD; bán kính seed 25 m (hết chồng geofence) | Claude Code | claude-sonnet-5-5 (docs + số liệu nhỏ) | xong, PR #47 merged 2026-12-03 23:35 (7 bán kính 25 m, test chống chồng, 72/72) | – |

## Git workflow (owner yêu cầu)
- Mỗi task một branch từ `develop`, PR vào `develop` trên `kutin2005gl/food-guide` (private, remote `foodguide`). Lead review rồi merge (`gh pr merge --merge`). Không push thẳng `develop`/`main`.
- `main` = commit import `07961d6` (không có DB, `ngrok.exe`). Local chỉ có `main`, `develop` và nhánh task đang làm; remote duy nhất là `foodguide`.
- Dọn folder 2026-11-30: đã xoá các bản copy cũ và nhánh cũ; bản lưu ở `D:\DoAnTMAT\tham-khao` (xem `DOC-TRUOC.md`).

## Đang làm / bước tiếp theo (cập nhật 2026-12-04 09:30)

### Sáng 04/12: kiểm thử trước khi merge main (owner yêu cầu, owner tự merge main)
- Đã merge vào develop: #60 (task 44: icon tab iOS 24x24, GPS lần đầu poll 1 s), #61 (task 45: README), #62 (task 46/46b: PRD web + `docs/prd/*.html`), #63 (task 47: audit bảo mật, 4 High đã sửa; báo cáo `docs/SECURITY-AUDIT.md`).
- Hồi quy trên develop 942c2aa: xUnit 87/87, Playwright e2e 30/30, WebAdmin/WebAPI build 0 lỗi, `npm audit` 0, NuGet không có gói lỗi, smoke bảo mật trên API tạm (login 429 sau 10 lần, event 429 sau 60, body lớn 413, file không phải ảnh 404 + nosniff, endpoint admin 401). Android emulator (task 48, Claude Sonnet 5.5): 9/9 PASS, có ANR 1 lần lúc emulator vừa boot (quá tải); evidence `D:/DoAnTMAT/evidence/48/`.
- Rate limit cấu hình bằng `RequestLimits:*` (mặc định login 10/phút/IP, event 60/phút/IP); sau ngrok mọi máy chung IP 127.0.0.1 (app gửi vị trí 15 s/lần, đủ cho ~10 máy).
- IPA mới nhất: `D:/DoAnTMAT/ios-ipa/latest/FoodGuideApp.ipa` (develop 942c2aa, URL ngrok), bản lưu `archive/2026-12-04_0859_942c2aa`.
- PR develop → main: lead mở, KHÔNG merge, chờ owner.
- CI lưu ý: GitHub Actions bị chậm sáng 04/12; job publish-ios của #60 chạy lại treo, lead merge dựa trên run 47241983902 cùng SHA đã thành công.

### Đêm 04/12 đã xong
- PR #51 (công tắc GPS), #52 (task 39: không đè bản gốc khi dịch / đồng bộ TTS), #53 (task 40: PRD + độ dài tour 740 m), #54 (task 41: cache Tour offline), #56 (task 42: Playwright timeout/retry), #57 (task 43: tile tour vẽ lại khi "Thử lại", tab Bản đồ báo lỗi + thử lại, hàng đợi analytics, bỏ ghi OSRM khi lộ trình ước lượng): ĐÃ MERGE.
- Task 43: Codex gpt-6.2-sol viết; Claude Sonnet 5.5 kiểm emulator (report 43c-43e, evidence `D:/DoAnTMAT/evidence/43/`). Lưu ý Leaflet 1.9.4: `redraw()` xin tile ở zoom lẻ khi `zoomSnap` < 1.
- IPA mới nhất: `D:/DoAnTMAT/ios-ipa/new/develop-20261204c/FoodGuideApp-unsigned-ipa/FoodGuideApp-unsigned.ipa` (develop a79ea00, URL ngrok; CHƯA cài thử iPhone).
- API 5200 đã khởi động lại 04/12 07:35 (owner duyệt), chạy develop 90fc45c từ thư mục chính; ngrok không đổi. Backup trước restart: `D:/DoAnTMAT/tham-khao/database/backup-2026-12-04-restart/` (DB + report/STATUS local cũ).

### Backlog
- Medium/Low từ audit bảo mật (`docs/SECURITY-AUDIT.md`): HTTPS/HSTS sau proxy, Swagger ở Production, API khách trả POI không hoạt động, MAUI cleartext/backup, thời hạn lưu telemetry, giới hạn chuỗi, deep link ID.
- App tiếng Anh: "1 TOURS"; tên/mô tả tour chưa dịch. `/api/analytics/summary` appOpens 0 trong khi usage = 3 (kiểm lại).
- Câu hỏi từ Codex (PRD web): có bắt buộc gán POI khi tạo Staff, ẩn lối tắt Admin trên Tổng quan của Staff?
- ANR khi mở nguội và thời gian mở tab Quán ăn ~11 s trên emulator Debug: chưa kết luận, đo trên máy thật/Release.
- Gửi lại analytics có thể trùng nếu mất response (API chưa có idempotency key).
- Hàng đợi analytics chỉ gửi bù khi có sự kiện mới hoặc mở lại app.

### Ghi chú cũ (2026-12-03/04)
- FIGMA (2026-12-04): owner đã thiết kế lại UI app và ưng: https://www.figma.com/design/JsA3jgLipYfWua1EGPqP9J/ (trang `Food Guide – Redesign`: component sheet, S1–S10 + S5b, S8b; trang `V2 Review` chưa xem được). Mở bằng Chrome được. Chờ owner chốt giao dựng XAML.
- (2026-12-04 ~00:45) Owner: Claude quota 95%, còn ~2h mới reset → giao việc còn lại cho Codex; lead tiết kiệm token. Task 38 (MP3 + lỗi app + UI Figma, gộp luôn task 35) ĐANG CHẠY: Codex gpt-6.2-sol high, worktree `../wt-codex-figma` branch `codex/app-figma` (tách từ codex/app-behavior), log `../codex-38.log`, report `.lead/reports/38-app-mp3-figma.md`, tmp `../tmp-38`, thiết kế `D:/DoAnTMAT/figma-export/`. Xong: lead review, commit theo phần, PR sau khi #48 merge. PR #48 (task 34) ĐÃ MERGE 2026-12-04 (publish-ios xanh), worktree/branch đã xoá.
- 01:30 04/12: task 38 xong code → PR #49 (CHƯA MERGE: chưa chạy trên máy). 38b Codex high đang kiểm emulator trong `../wt-codex-figma` (log `../codex-38b.log`, report `.lead/reports/38b-verify.md`). Xong: review ảnh/video, commit fix, push, CI xanh → merge.
- 02:07 04/12: 38b Codex không chạy được ADB (sandbox). PR #49 conflict với #46 (TourDetailPage). Đang chạy: worker Claude Sonnet 5.5 (task 38c: giải conflict giữ lộ trình thật + kiểm emulator), log `../claude-38c.log`, report `.lead/reports/38c-merge-verify.md` trong `../wt-codex-figma`. Xong: review, commit merge, push, CI xanh → merge → build IPA. Máy ít RAM (~400 MB free).
- 02:5x 04/12: PR #49 ĐÃ MERGE (MP3 + UI Figma + fix OSRM 403, theme tím). Đang chạy: IPA workflow run 47186706359 (tải về `D:/DoAnTMAT/ios-ipa/new/`, tên file mới, không ghi đè); worker Claude 28c chụp ảnh app cho README trong `../wt-agy-readme` (đã merge develop; xong: review, commit, PR, CI, merge). Chưa kiểm: MP3 Azure trên máy, S2/S4/S5b, QR camera. Thư mục cũ chờ xoá sau reboot: wt-codex-app-behavior, wt-codex-figma.
- PR #50 (task 28 README) ĐÃ MERGE. Đang chờ CI PR #51 (công tắc GPS, `../wt-lead-gps`) → merge → chạy `ios-ipa.yml` với URL ngrok → tải về `D:/DoAnTMAT/ios-ipa/new/`. Lượt IPA 47186706359 lead tự huỷ. Backlog thêm: docs/PRD.md còn ghi chưa phát MP3 + popup QR; worker 28c đã gọi Azure Speech thật 1 lần (API tạm đọc user-secrets) → lần sau đặt key giả.
0. HANDOFF (2026-12-03 khuya, owner /clear):
   - PR #46 (task 36) và #47 (task 37) ĐÃ MERGE 2026-12-03, worktree + branch đã xoá.
   - Task 34 Codex (high) có thể còn chạy: kiểm `../codex-34.log`, report `.lead/reports/34-app-behavior.md`, evidence `.lead/evidence/34/` trong `../wt-codex-app-behavior`. Codex không commit được → lead commit, PR, CI (publish-ios = nơi duy nhất compile app), merge. Kẹt → gọi Claude Code cộng sinh.
   - Sau 34: giao (a) app phát MP3 `GET /api/Audio/{poiId}/{lang}`, lỗi/timeout → TTS máy; (b) fix app từ phát hiện worker: vòng tròn tối thiểu 80 m `MainPage.xaml.cs:142` → dùng đúng radius, tâm bản đồ mặc định Đà Nẵng → Vĩnh Khánh, `PoiDetailPage` không tới được (bỏ hoặc nối), `Models/TourPoiDisplayItem.cs` thừa, ANR.
   - Backlog: lỗi dịch đè text gốc (backend); độ dài tour "~1.5 km" sai (thật ~740 m) trong PRD + seeder; DB thật đổi bán kính 25 m bằng `tools/update-real-db` CHỈ sau khi owner test chồng geofence trên iPhone, chạy `--dry-run` trước (tool ghi đè toàn bộ nội dung 7 quán, có backup).
   - Đang chạy (lead mở, giữ): API 5200 (DB thật), WebAdmin 5210 (`http://localhost:5210`), ngrok 1 tunnel duy nhất → 5200. KHÔNG thêm tunnel thứ 2 (gói free dùng chung domain, làm hỏng API).
1. #38 (fix bản đồ) và #39 (T1 Playwright) ĐÃ MERGE. Lead chạy lại T1: 31/31 pass, không còn annotation "needs Căn giữa". Máy lead cần `npx playwright install chromium` (đã cài).
2. A2 (brief 26) đang chạy: Codex gpt-6.2-sol high, `--add-dir D:/Android --add-dir ../tmp-a2`, report `.lead/reports/26-a2-emulator-test.md`. Brief thêm: nộp `app-map.png`, `app-narrating.png` trong `.lead/evidence/a2/`. Xong: review report + video, tắt process còn sót (của task), xoá `../tmp-a2`.
3. 28b đang chạy: Claude Code Opus 5.5 (owner cho dùng Opus 2026-12-03) chụp `admin-pois-laptop.png`/`admin-pois-phone.png` bằng spec `@readme` (viewport, không full-page) trong `../wt-agy-readme`. Xong: review ảnh + diff, rồi chép 2 ảnh app từ A2 vào `docs/images/screenshots/`, push `codex/readme`, PR, CI xanh thì merge.
4. Sau đó: commit STATUS qua PR nhỏ (`lead/status`).
5. #40 merge (tile OSM Germany). Ảnh README phải chụp với tile THẬT (spec `@readme` bỏ mock tile) → giao 28b vòng 2 sau khi vòng 1 xong. Ảnh app từ A2 dùng build trước #40 (nền trắng) → chụp lại 2 ảnh app sau, khi rảnh emulator.
6b. Owner duyệt public API bằng ngrok (2026-12-03) để test IPA trên iPhone. Đang chạy (lead mở): API develop + DB thật `WebAPI/FoodGuide.db` ở `http://0.0.0.0:5200` (Development, log `../api-5200.log`), ngrok `%APPDATA%/npm/node_modules/ngrok/bin/ngrok.exe` (PID trong `../ngrok.pid`) → domain cố định `https://unruminant-meticulously-delois.ngrok-free.dev`. Sau task 30: chạy workflow `ios-ipa.yml` trên develop với `api_base_url` = URL ngrok, tải IPA về `D:/DoAnTMAT/ios-ipa/`. Script cho owner bật lại: `D:/DoAnTMAT/start-demo.bat` (API 5200 + ngrok). IPA mới (develop b975624: fix crash + logo, API = URL ngrok): workflow run 47140730076 XONG → `D:/DoAnTMAT/ios-ipa/new/FoodGuideApp-ngrok.ipa` (đã kiểm: có URL ngrok trong dll + icon mới). Owner tự ký eSign/Sideloadly.
7. Task 30 + 31 ĐÃ MERGE (#44, #43). Tiếp: chạy lại A2 (brief 26) từ develop mới SAU khi task 32 trả emulator → video + 2 ảnh app → README PR. Owner sẽ thiết kế lại UI app trên Figma từ ảnh task 32 → khi có thiết kế: giao worker dựng XAML.
8. 28b ghi chú: suite e2e flaky trên phone khi máy tải nặng (login/heading chậm) → cân nhắc `retries`/timeout trong playwright.config (backlog).
6. Task 29 (iOS IPA): owner chốt 2026-12-03 có eSign/Sideloadly để tự ký → CI chỉ build IPA không ký, workflow chạy tay (`workflow_dispatch`) + tag `v*`, KHÔNG chạy mỗi PR (repo private: phút macOS x10). Xong: lead review, push, chạy workflow, lấy artifact.
- Đề xuất sau: app phát MP3 server (Azure) khi TTS máy lỗi -7/thiếu giọng.
- Worker mới: Claude Code CLI (owner đồng ý 2026-12-03; prompt phải nói rõ là WORKER, bỏ qua vai lead trong CLAUDE.md; cấp `--allowedTools` hẹp): `claude -p --model claude-sonnet-5-5 --permission-mode acceptEdits "..." < /dev/null > ../claude-NN.log`, worktree + branch `claude/<slug>`, dùng chung quota Claude với lead. Đề xuất task thử: 28 (chụp 4 ảnh README + hoàn tất).
- Codex ↔ Claude cộng sinh (owner 2026-12-03): brief Codex luôn ghi "cùng một lỗi sau 2 lần thử thì dừng, viết mục 'Cần hỗ trợ' (lỗi, đã thử gì, log)"; lead giao Claude Code (`claude -p`, Opus cho lỗi khó, Sonnet cho việc thường; prompt nói rõ là WORKER) hỗ trợ trong cùng worktree, kèm report Codex. Áp dụng ngay cho PR #42 iOS nếu job macOS fail.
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

## Owner trả lời PRD mục 9 (2026-12-03)
1. Chạy nền iOS: CÓ. 2. Popup QR Mạnh/Yếu: lead quyết → BỎ. 3. Bán kính Cài đặt: SỬA. 4. MP3 server (Azure): owner ĐỒNG Ý, kèm fallback giọng điện thoại (task 35 server; phần app phát MP3 làm SAU task 34). Owner yêu cầu sửa luôn các lỗi agent tìm thấy (task 37 + backlog: tâm bản đồ mặc định Đà Nẵng, PoiDetailPage không có đường vào → làm sau 34 vì đụng app). 5. Lộ trình Tour: CÓ, lộ trình rõ.

## Questions for owner
- [04/12 09:30] Xem PR develop → main (kết quả kiểm thử + bảo mật trong mô tả PR) rồi tự merge.
- [04/12 09:30] Cài IPA mới (`ios-ipa/latest`) kiểm icon tab + GPS lần đầu; mở nguội app vài lần xem có treo (ANR) không.
- [04/12] Test trên iPhone (IPA develop-20261204c): chạy nền/khoá màn hình, nghe MP3, QR camera, lộ trình tour, tắt mạng.
- [04/12] DB thật còn mô tả tour "1,5 km" và bán kính cũ: cập nhật bằng `tools/update-real-db` (dry-run trước) sau khi test iPhone.
- [04/12] 4 file ảnh bị xoá chưa commit ở thư mục chính `WebAPI/wwwroot/images/pois/poi_{1,2,3,6}`: không rõ nguồn gốc, giữ xoá hay khôi phục?
- [04/12] Xoá được không: worktree `wt-codex-a2-emulator` (có evidence A2 chưa commit), nhánh remote `lead/wave2`, các thư mục thừa `wt-agy-readme`, `wt-codex-{app-behavior,app-crash,app-screens,figma,server-audio,e2e,applast}`, `wt-lead-status`.
- [04/12] Lưu ý: một worker đã gọi Azure Speech thật 1 lần (đọc key từ user-secrets); sau đó các brief dùng key giả.
- [Chờ duyệt 2026-12-03] Máy lead build Android lỗi `NETSDK1147: wasm-tools-net9` (cả trên develop, SDK 10.0.404; build A2 trước đó vẫn OK). Đề xuất chạy `dotnet workload restore` / `dotnet workload install wasm-tools-net9` (cài workload hệ thống, cần owner đồng ý).
- [Chờ duyệt] Xoá `D:\DoAnTMAT\run\` (bản build web cũ 5200/5210, đang tắt)?
- [Chờ duyệt] Xem video A2 `TONG-HOP.mp4` + ảnh README khi xong.
- (không có) — Azure key đã có trong user-secrets, đã thử TTS thật vi/en OK, cache MP3 chạy (2026-12-03).

## Tiến độ Phase 3 (cập nhật 2026-12-02 đêm)
- Quy tắc owner: effort worker từ medium trở lên (không low); research chỉ để local (`.lead/research/*` bị ignore, trừ poi-data.md); chỉ merge khi CI xanh hẳn; agy headless cần `--settings '{"permissions":{"allow":["read_file(**)","read_file(*)","list_dir(**)","grep_search(**)","find_by_name(**)"]}}'`; DESIGN.md bị git-exclude cục bộ nhưng đã `add -f` vào repo; chạy worker từ trong worktree (cd + kiểm tra pwd).
- XONG/merge: #22-#27 (docs, D1 research, DESIGN, U1 khung UI, D2 seed 7 POI Vĩnh Khánh + updater), #28 U2 (POI/bản đồ/dịch/audio), #29 U3 (Tour/QR), #30 U4 (Tổng quan/Thống kê/Giám sát/Tài khoản/Đăng nhập), #31 T0 (68 test, coverage 96.3%, CI in coverage). R1 market research xong (local `.lead/research/market.md`).
- CHƯA LÀM (thứ tự): (1) chạy `tools/update-real-db` lên DB thật `WebAPI/FoodGuide.db`: dry-run rồi `--apply` (tự backup), sửa POI id 6 lat 160; (2) fix bug Tour: tạo/sửa Tour lưu được nhưng serialize response lỗi vòng tham chiếu (Codex, kèm test success-path); (3) T1 Codex Playwright: video + WCAG + responsive WebAdmin, lưu `.lead/evidence/`; (4) A1 agy app MAUI (bản đồ trên, tự TTS + "Đang thuyết minh" + Dừng); (5) A2 Codex test emulator (screenrecord); (6) README ảnh chính + docs.
- Preview: WebAdmin develop http://localhost:5310 -> API http://localhost:5200 (API chạy từ `D:\DoAnTMAT\run\api-new` ở Development, DB thật, build cũ chưa có D2). 5110/5210 đang tắt; khi owner duyệt UI thì restart dashboard 5210 từ develop.
- Folder Windows khoá, xoá sau reboot: `../wt-codex-seed-db`, `../wt-lead-android-bugfix`, các `../wt-agy-*` cũ.
- DB thật đã cập nhật 2026-12-03 bằng `tools/update-real-db --apply` (backup trong WebAPI/ + `tham-khao/database/backup-2026-12-03`), sửa POI 6, còn 11 POI.
