# Task 69: README screenshots of the redesigned admin pages

Worker: Claude Sonnet 5.5 (docs + Playwright screenshots).

## Goal
README still shows only the old POI page. Add up-to-date screenshots and short descriptions of the redesigned WebAdmin pages so the project reads well on a CV.

## Context
- `README.md` (section with `docs/images/screenshots/`, around line 370-390), `tests/e2e/specs/readme-shots.spec.ts`, `tests/e2e/run.mjs`, `tests/e2e/README.md`, `tests/e2e/specs/fixtures.ts`.
- Pages: Tổng quan `/`, Điểm đến `/pois`, Nội dung thuyết minh `/translations`, Audio `/audio`, Tour `/tours`, Mã QR `/qr`, Duyệt dữ liệu `/review`, Thống kê `/analytics`, Giám sát `/monitoring`, Tài khoản `/users` (check the real routes in `WebAdmin/Components/Pages`).
- This machine cannot load OpenStreetMap tiles (`tile.openstreetmap.org` does not resolve). The existing `@readme` test waits for tiles and fails here. For map pages, hide or accept the empty tile layer; do not wait for tiles.

## Scope
- `tests/e2e/specs/readme-shots.spec.ts`: add `@readme` shots for the pages above at laptop 1280x800 (phone only for 2 pages: Điểm đến and Tour). Shots must not depend on tiles; seed a little realistic data through the API in the test if a page would be empty (Vietnamese names, no "e2e-" junk visible).
- `docs/images/screenshots/admin-*.png` (new/updated, keep each under ~400 KB).
- `README.md`: a compact gallery (table, 2 columns) with one Vietnamese/English caption line each. Keep the rest of README unchanged.
- `tests/e2e/README.md` if the command changes.
- `.lead/reports/69-readme-admin-shots.md`.

## Out of scope
- No app/source code changes, no new packages.

## Acceptance
- From `tests/e2e`, with env `CI=1` and `AzureTts__Key=dummy`: `npm test -- --grep @readme` passes on this machine; then `npm test -- --grep-invert @readme` still passes (ports 5841-5843 must be free; wait if busy, never kill processes). `npm ci` is done.
- Open every new PNG and check: light theme, no error banners, no test-junk names, sidebar visible with the logo.

## Report
Markdown in `.lead/reports/69-readme-admin-shots.md`. Do not git commit.
