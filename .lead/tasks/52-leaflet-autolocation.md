# Task 52 — Map attribution links must not trap the WebView; get the location automatically on app start

Worker: Codex `gpt-6.2-sol`, effort medium. Branch `codex/leaflet-autolocation` from `develop`, worktree `../wt-codex-leaflet-autolocation`.
Owner approved 2026-12-06 (wave A of the nationwide plan).

## Goal
(a) Tapping "Leaflet" / "OpenStreetMap" in a map's attribution opens the page in the WebView itself; the map is gone and the user has to kill the app. Fix it on all 3 maps.
(b) Remove the GPS switch. The app gets the location by itself when it opens; the user only answers the system permission prompt once.

## Context (read first)
- `AGENTS.md`.
- `mobile-app/FoodGuideApp/MainPage.xaml` + `MainPage.xaml.cs`: map HTML (~line 80-110, `L.map`), `gpsSwitch` (xaml line 47), `OnGpsToggled` (~1332), start tracking (~291-336, already has a "location_permission_explained" explanation), `GetLocation` (~603), tracking loop (~423).
- `mobile-app/FoodGuideApp/Resources/Raw/tour-map.html` + `TourDetailPage.xaml.cs` (loads it, ~127; reads location ~359).
- `mobile-app/FoodGuideApp/Services/PlaceMap.cs` + `PoiInfoPage.xaml.cs` (~68, `detailMap`).
- `mobile-app/FoodGuideApp/SettingsPage.xaml(.cs)`, `Services/LocalizationHelper.cs` (6 languages: vi, en, zh, ko, ja, fr; follow the existing pattern).

## Scope (files allowed to change)
`mobile-app/FoodGuideApp/**` only (MainPage, TourDetailPage, PoiInfoPage, SettingsPage, PlaceMap, tour-map.html, LocalizationHelper, new files under `Services/` or a new page if needed). No API, WebAdmin, Shared, tests of other projects.

### (a) Attribution links
1. Every map WebView (MainPage `mapWebView`, TourDetailPage `tourMap`, PoiInfoPage `detailMap`) gets a `Navigating` handler: if `e.Url` starts with `http://` or `https://` → `e.Cancel = true` and open it with `Browser.Default.OpenAsync(url, BrowserLaunchMode.External)` (or SystemPreferred), wrapped in try/catch. Do not block the WebView's own initial load (HtmlWebViewSource / about:blank / data: / file: / the base URL used by the page, check what it is on Android and Windows). Put the check in one shared helper, not 3 copies.
2. In all 3 map HTMLs call `map.attributionControl.setPrefix(false)` (removes the "Leaflet" link). KEEP `© OpenStreetMap contributors` (licence requirement) and the OSRM attribution in tour-map.html.

### (b) Automatic location
1. Remove `gpsSwitch` and `OnGpsToggled` from the main screen.
2. First app open: show the explanation screen/dialog (why we need location: narration when you are near a food stall, nearest tours), in the current app language (6 languages), then request `LocationWhenInUse`. Show it only once (Preference flag).
3. Already granted → get the location automatically on every start, no prompt.
4. Denied (or location services off) → do not ask again on every start. Show a non-blocking choice "Chọn tỉnh/thành" (6 languages): a picker of the 34 provinces/cities of Vietnam (administrative units after the 2025 merger) with one approximate centre coordinate each, in a new `Services/Provinces.cs`. Save the choice in Preferences and use its centre as the user's approximate position (map centre now; tour sorting in wave B). Provide a way to retry permission later (button that opens app settings if permanently denied).
5. Settings page: add an option "Dùng vị trí của tôi" (on by default) so the user can turn location off; when off, no GPS requests at all and the province choice is used. Text in 6 languages.
6. Add one reusable helper, e.g. `Services/LocationProvider.cs`: `Task<ApproxLocation?> GetApproximateLocationAsync()` = last known location first, else one `GeolocationAccuracy.Low`/`Medium` request with a short timeout; result cached for the session; falls back to the chosen province. Wave B (nearest tours) will call this; TourDetailPage ~359 should use it.
7. Continuous tracking (the existing geofence/narration loop and its background mode from task 34) is "on a tour" mode: start it automatically only when permission is granted and the Settings option is on; never start a high-accuracy loop just to sort or centre. Keep narration behaviour unchanged otherwise.

## Out of scope
Nearest-tour API/sorting (wave B), food-street data import, UI redesign, Figma changes. Do not touch API 5200, dashboard 5210, ngrok, the real DB. Do not commit (lead commits).

## Acceptance
- `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android` → 0 errors, no new warnings vs develop (state the counts).
- Emulator (AVD `foodguide_api35`, SDK `D:/Android`; use a temporary API on a 58xx port with a temp DB and `AzureTts__Key=dummy`, never 5200): ONE summary video `D:/DoAnTMAT/evidence/52/TONG-HOP.mp4` (adb screenrecord, segments joined if needed) that covers, in order:
  1. Fresh install (`pm clear`) → explanation screen → ALLOW → location found automatically, no switch on screen.
  2. Tap "© OpenStreetMap" on the main map → opens in the external browser; go back → app still on the map. Same on the Tour detail map and the POI info map. The "Leaflet" link is gone.
  3. Fresh install again → DENY → province picker → pick a province → map centres there; Settings shows the location option; turning it off stops GPS requests.
- If the sandbox blocks adb/emulator, say so under "Cần hỗ trợ" and stop after the build; the lead will hand the emulator part to another worker.
- Same error twice after 2 attempts → stop, write "Cần hỗ trợ" (error, what you tried, log path).

## Report (`.lead/reports/52-leaflet-autolocation.md`)
Summary · files changed · commands + results (build counts, emulator steps) · evidence path · open issues / Cần hỗ trợ.
