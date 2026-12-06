# Task 61: Nội dung thuyết minh + Audio pages v2 (by region → area → shop)

Worker: Claude Code `claude-sonnet-5-5`. You are a WORKER: ignore the tech-lead role in CLAUDE.md.
Branch `claude/content-audio` from `develop`, worktree `../wt-claude-content-audio`.

## Goal
Redesign the Nội dung thuyết minh page (`Translations.razor`) and the Audio page (`AudioManagement.razor`) to match the owner-approved mockups. The owner must be able to find any POI quickly in a database of 100+ POIs across the country.

## Context (read first)
- `AGENTS.md`, `PRODUCT.md`.
- Approved mockups: `.lead/design/region-b/NoiDung.dc.html` and `.lead/design/region-b/Audio.dc.html`.
  - They are HTML with inline styles; the data is in `renderVals()`.
  - Translate them to Blazor + CSS isolation with the existing tokens. Do not copy inline styles.
- Reports `.lead/reports/60-*.md`, `63-*.md` and `66-*.md`. They cover:
  - `RegionBrowser`, `RegionCatalog`, and the query string (`?mien=&tinh=`). Reuse them.
  - The area → shop model: `Poi.ParentPoiId`, `PoiDto.ParentName`, `ChildCount` and `TranslationCount`. The list groups shops under their area, as on Điểm đến.
  - Staff scope: `GET /api/poi` already returns only the Staff's scope, which is an area plus its shops, or one shop.
- Existing pages and their APIs: `TranslationController`, `TtsController`, `AudioController`, `AudioQueueController`, and `LanguageController` (SupportedLanguages).

## Scope
Files you may change:
- `Translations.razor` and `AudioManagement.razor`, with their `.razor.css` files.
- New small shared components under `Components/Shared/` if needed.
- Their e2e specs.
- Do not touch Pois.razor, Users.razor, QrManagement.razor or TourManagement.razor: another task changes QR and Tour in parallel.
- Backend changes only if they are small and additive. Prefer the existing endpoints.

### Nội dung thuyết minh (NoiDung mockup)
- Region tabs and province cards.
  - Each card shows "N điểm" and how many have full translations.
  - A "Tìm khắp cả nước" search finds areas and shops by name.
- On the left, a list grouped as area ▸ shops. On the right, the editor for the selected POI:
  - A breadcrumb, "Miền › Tỉnh › Khu".
  - The Vietnamese source text ("Bài thuyết minh tiếng Việt (bản gốc)"), with "Lưu nội dung".
  - "Nghe thử bằng trình duyệt": browser `speechSynthesis` only, never Azure.
  - A per-language status, either "Đủ 6 ngôn ngữ" or "Thiếu bản dịch".
  - "Dịch lại 5 ngôn ngữ", using the existing translate flow. GTranslate is free.
- Chips: Tất cả / Thiếu bản dịch / Chưa có bài / Đủ 6 ngôn ngữ.
- The header counter reads, for example, "7 / 59 điểm đã có bài thuyết minh đủ 6 ngôn ngữ".
- **Remove the "Dịch tất cả" button.** It belongs on the Ngôn ngữ page. Do not redesign the Ngôn ngữ page.

### Audio (Audio mockup)
- The same region, area and shop navigation.
- Each POI row shows each language's audio state (Nghe được / Chưa có / Lỗi), with a play button and "Tạo lại".
  - "Tạo lại" uses the existing queue, which calls Azure TTS and costs money. Keep the existing confirmation, and never trigger it automatically.
  - e2e tests use the dummy key, so do not depend on real audio being generated.
- A POI with no Vietnamese text shows "Chưa có bài", with a link to Nội dung thuyết minh: "Điểm chưa có bài thuyết minh sẽ không có audio".

### Both pages
- Staff: remove the client-side filter on `Session.PoiId`. Trust `GET /api/poi`, which returns the Staff's scope. A Staff holding an area sees the area and its shops, with no region bar.
- Loading, empty and error states in Vietnamese. Use real buttons and links, keyboard support, and WCAG AA. Status is never shown by colour alone. On a phone, the editor opens below the list.

## Out of scope
- MAUI, the Ngôn ngữ page, the real DB, ports 5200/5210, ngrok.
- No real Azure calls.
- Do not commit or push.

## Acceptance
- `dotnet build FoodGuide.Tests.slnx`: 0 errors, no new warnings.
- `dotnet test FoodGuide.Tests.slnx --no-restore` passes, with tests for any backend change.
- e2e passes everything; state the counts.
  - Run it with `CI=1 AzureTts__Key=dummy`:
    `cd tests/e2e && CI=1 AzureTts__Key=dummy npm test -- --grep-invert '@readme|@demo' --reporter=line --output=node_modules/.cache/pw`
  - If your shell refuses the inline env vars, use a small wrapper script.
  - Run `npm ci` first if `node_modules` is missing.
  - Update the existing specs.
  - Add flows for:
    1. Seed an area with 2 shops.
    2. Find a shop by search.
    3. Edit and save its Vietnamese text.
    4. The "Thiếu bản dịch" chip filters correctly.
    5. A Staff holding the area sees both shops on both pages.
  - Tag every seeded name per attempt.
- Run the specs you touched with `--repeat-each 3 --retries 0`.
- **The e2e runner uses the fixed ports 5841–5843, and another worker may run e2e at the same time.**
  - Before every run, check that all three ports are free, with `node -e` listening on 5841, 5842 and 5843.
  - If any is busy, wait about 2 minutes and check again.
  - Never kill other processes.
- Screenshots go to `D:/DoAnTMAT/evidence/61/`, at 1440×900 and 390×844, taken with a throwaway script.
- If the same error happens twice, stop and write a "Cần hỗ trợ" section in the report.

## Report `.lead/reports/61-content-audio-pages.md` (in the worktree)
Summary · files changed · commands + results · screenshot paths · open issues.
