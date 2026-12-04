# Task 02: remove Blazor template pages (roadmap 0.3)

## Goal
The unused template pages are gone from the dashboard.

## Context (read first)
`AGENTS.md`, `WebAdmin/Components/Pages/`, `WebAdmin/Components/Layout/NavMenu.razor`

## Exact scope (files you may change)
- Delete `WebAdmin/Components/Pages/Counter.razor`
- Delete `WebAdmin/Components/Pages/Weather.razor`

If anything else references these pages or their types, stop and report it.

## Out of scope
All other files, including layout and styles.

## Acceptance criteria
1. `dotnet build WebAdmin/WebAdmin.csproj` succeeds with no new warnings (baseline: only NU1510 for `Microsoft.Extensions.Http`).
2. `git grep -nE 'Counter\.razor|Weather\.razor|href="(counter|weather)"|@page "/(counter|weather)"' -- WebAdmin` returns nothing.

## Commit
`chore: remove unused Blazor template pages`

## Report format
```
## Report: 02
- Summary: …
- Files changed: …
- Commands run + result: …
- Open issues / questions for lead: …
```
