## Report: 28-readme-docs

1. Updated the visitor app section with the map layout, nearest POI card, and narration banner. The section explains how **Dừng** stops playback immediately and when the banner disappears.
2. Added the dashboard’s warm light theme, laptop and phone navigation, sign-in layout, and WCAG AA design target. Linked to `DESIGN.md` for the design tokens.
3. Added a two-column table with the four requested screenshot paths and kept the four demo steps.
4. Removed the screenshot item from Suggested next steps.

- **Files changed** — [README.md](D:/DoAnTMAT/feature_update/wt-agy-readme/README.md) only. Left the changes uncommitted for the lead.
- **Verification** — `git diff --check` passed. All 15 internal heading links resolve. `dotnet test tests/WebAPI.Tests` stopped during restore because the sandbox denied access to the user-level `NuGet.Config`. No project files changed.
- **Open items for the lead** — The four screenshot assets are pending. `PRODUCT.md` was absent from the checkout. The README describes WCAG AA as a design target, and conformance remains unverified.