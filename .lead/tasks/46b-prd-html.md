# Task 46b — PRD as HTML pages (round 2 of task 46)

## Goal
Owner wants to read the PRD as web pages. Turn `docs/prd/` into a small set of self-contained HTML pages.

## Context (read first)
- `docs/prd/web.md` (your round-1 output, the web PRD), `docs/prd/README.md`
- `docs/PRD.md` (overall PRD, keep it as the Markdown source of truth)
- `DESIGN.md` / WebAdmin CSS (`WebAdmin/wwwroot/*.css`) for colours: green `#00704a`, warm light background, light theme.

## Exact scope (files allowed to change)
- Create `docs/prd/index.html` — table of contents: short intro + cards linking to `web.html` and `tong-quan.html`, plus a link to `../PRD.md`.
- Create `docs/prd/web.html` — full content of `web.md` as HTML (all sections 1–9, all tables, F-20..F-30, F-41).
- Create `docs/prd/tong-quan.html` — full content of `docs/PRD.md` as HTML (do not drop sections or tables).
- Delete `docs/prd/web.md` (HTML is now the format for the web PRD); update `docs/prd/README.md`: lists the pages, says "open index.html in a browser", and notes **tong-quan.html must be regenerated when docs/PRD.md changes**.
- Update the one link line you added in `docs/PRD.md` so it points to `prd/index.html`.
- Optional: a small Node script `docs/prd/build.mjs` ONLY if you use one to generate HTML; it must have zero npm dependencies. Otherwise write HTML by hand.

## Requirements
- Each page is one self-contained file: inline `<style>`, no external CSS/JS/fonts/CDN, works offline by double-click (file://).
- `<html lang="vi">`, UTF-8, viewport meta, semantic headings, sidebar TOC with anchor links (sticky on desktop, collapses above content on phones < 800px), readable tables (horizontal scroll on phones), top nav linking the 3 pages.
- Light theme matching the dashboard; WCAG AA contrast. No JavaScript needed (if any, tiny and inline).
- Vietnamese text kept exactly; links between pages relative.

## Out of scope
Any code outside `docs/`. Do not commit.

## Acceptance
- Every heading of `web.md` and `docs/PRD.md` appears in the corresponding HTML (state how you checked).
- All internal anchors/relative links resolve (write a quick check, report count).
- No `http(s)://` references to scripts/styles/fonts (`grep` proof).
- Playwright screenshots (desktop 1280 and mobile 390) of each page saved to `D:/DoAnTMAT/evidence/46b/` if Playwright from `tests/e2e/node_modules` works offline; otherwise say so.

## Report
Summary · files changed · commands + results · open issues.
