# Food Guide: Culinary Audio Guide System

[![CI](https://github.com/kutin2005gl/food-guide/actions/workflows/ci.yml/badge.svg?branch=develop)](https://github.com/kutin2005gl/food-guide/actions/workflows/ci.yml)

Food Guide is a location-based audio guide for local food spots. Visitors browse places and curated tours on a map, scan QR codes to open a point of interest (POI), and hear its narration in their chosen language. When a visitor walks into a POI's geofence, the app can narrate it automatically. Administrators and staff manage the content from a web dashboard.

> The visitor app and dashboard use Vietnamese as their primary interface language.

## Highlights

- Triggers multilingual narration from GPS geofences, with background tracking through an Android foreground service and iOS Core Location.
- Plays server-generated MP3s cached by text and voice, with on-device text-to-speech when download or playback fails.
- Caches POIs and tour stops locally, shows OSRM walking routes with a straight-line fallback, and queues usage and listening events for later delivery.
- Enforces Admin and assigned-POI Staff permissions in the API. Vietnamese edits refresh translations, and edits in other languages fill missing translations only.
- Uses Playwright for phone and laptop dashboard workflows, GitHub Actions for .NET builds and tests, and a separate workflow to package an unsigned iOS IPA.

## Table of contents

- [Highlights](#highlights)

1. [Introduction](#1-introduction)
2. [Features](#2-features)
3. [Architecture](#3-architecture)
4. [Tech stack](#4-tech-stack)
5. [Project structure](#5-project-structure)
6. [Getting started](#6-getting-started)
7. [Configuration](#7-configuration)
8. [API reference](#8-api-reference)
9. [Database](#9-database)
10. [Design diagrams](#10-design-diagrams)
11. [Demo](#11-demo)
12. [Troubleshooting](#12-troubleshooting)
13. [Limitations and future work](#13-limitations-and-future-work)

## 1. Introduction

Visitors exploring a food street often have no easy way to learn the story behind each stall, especially in their own language. Food Guide delivers that story on their phone, triggered by location or by a QR code placed at the venue.

| User | What they do |
| --- | --- |
| Visitor | Uses the app without an account: map, tours, QR scanning, narration |
| Admin | Manages all POIs, tours, languages, users, and QR codes; views analytics and monitoring |
| Staff (stall owner) | Manages the content, audio page, and QR code of their assigned POI |

The product requirements document (Vietnamese) is [docs/PRD.md](docs/PRD.md): features with acceptance criteria, main user flows, app screens for design, and a field test checklist.

## 2. Features

### Visitor app

- **Map and GPS tracking** on a Leaflet / OpenStreetMap view, with POI markers and geofence circles. The nearest POI card sits below the home map. Visitors can retry loading the map if it fails. Bottom tabs lead to the map, the POI list, tours, and settings.
- **Automatic narration** when the visitor enters a geofence. Higher priority wins, then the shorter distance. During playback, a card shows the “Đang thuyết minh” badge, the POI name, the language, playback progress, and a **Dừng** button to stop narration immediately. The card hides automatically when playback ends.
- **Audio queue** that plays one narration at a time, suppresses duplicates, applies cooldowns, drops stale jobs, and responds to Android audio focus.
- **Server MP3 narration with a text-to-speech fallback:** the app plays the API's audio for the selected language and uses on-device text-to-speech when download or playback fails and narration text is available.
- **POI list** with search and sorting by distance or name, and **POI details**.
- **Tours** with numbered stops, walking distance, and duration from the public OSRM foot-routing service. If routing fails or times out, the app shows a straight-line estimate between stops. Visitors can retry from the tour detail screen.
- **Geofence radius setting:** each POI's own radius, or one custom radius from 10 to 200 m.
- **QR scanning** (Android and iOS) to open a POI.
- **Deep links** in the form `foodguide://poi/{id}`.
- **Six languages:** Vietnamese, English, Chinese, Korean, Japanese, and French.
- **Offline browsing** uses locally cached POIs and tours, including ordered tour stops, after a successful download.
- **Anonymous analytics** uses a guest session ID and a bounded, persistent queue for listening, geofence, and app usage events such as opens and QR scans. The app retries pending events on a later enqueue. Location samples use a single delivery attempt.
- **Background location tracking** uses an Android foreground service and iOS Core Location while tracking is active and the required permissions are granted.

### Admin dashboard

The dashboard uses a warm light theme only, with a sidebar on laptops and bottom navigation on phones. The sign-in page hides the navigation menu. The design targets WCAG AA accessibility. See [DESIGN.md](DESIGN.md) for the design tokens.

| Page | Route | Admin | Staff |
| --- | --- | :---: | :---: |
| POI management and image upload | `/pois` | All POIs | Assigned POI |
| Narration content and auto-translation | `/translations` | All POIs | Assigned POI |
| Audio management and browser voice preview | `/audio` | All POIs | Assigned POI |
| Tour management | `/tours` | Create, edit, delete | View |
| QR codes and landing page links | `/qr` | All POIs | Assigned POI |
| Supported languages | `/languagesetting` | Yes | No |
| User accounts (create, lock, unlock) | `/users` | Yes | No |
| Analytics (top POIs, listening time, trends, heatmap) | `/analytics` | Yes | No |
| Monitoring (devices, app opens, QR scans, listens) | `/monitoring` | Yes | No |

Saving Vietnamese narration attempts to refresh all other configured languages. Saving narration in another language saves that edit and fills only missing translations.

The API enforces these role and POI permissions using JWT bearer authentication (see [API access and roles](#api-access-and-roles)).

### Public QR landing page

Scanning a POI's QR code with a phone camera opens `/p/{poiId}`: a web page with the narration, a language selector, an **Open in app** button, and an app download link.

## 3. Architecture

The visitor app, the admin dashboard, and the QR landing page share one Web API. The MAUI app handles geofence detection and narration playback, while the API serves POIs, tours, and Azure-generated MP3s. The app caches POIs, tours, and pending analytics and usage events locally. It requests map tiles and walking routes directly from external services. Diagram labels are in Vietnamese.

```mermaid
flowchart LR
    subgraph PHONE["Điện thoại khách"]
        APP["App khách<br/>.NET MAUI"]
        MAPV["Bản đồ Leaflet<br/>trong WebView"]
        TTSD["TTS của thiết bị<br/>(dự phòng)"]
        GPS["Vị trí nền<br/>Android / iOS"]
        LOCAL[("Preferences + bộ nhớ đệm POI, tour<br/>và hàng đợi sự kiện")]
        CAM["Camera trình duyệt"]
    end

    subgraph SERVER["Máy chủ"]
        API["Web API<br/>ASP.NET Core .NET 10"]
        DB[("SQLite<br/>EF Core 9")]
        FILES[("wwwroot<br/>ảnh POI, audio cache")]
        LAND["Landing page<br/>/p/{poiId}"]
    end

    ADMIN["WebAdmin<br/>Blazor Server"]
    STAFF(["Admin / Staff"])

    subgraph EXT["Dịch vụ bên ngoài"]
        OSM["Tile bản đồ<br/>OpenStreetMap"]
        OSRM["OSRM<br/>đường đi bộ"]
        GT["Google Translate<br/>qua GTranslate"]
        AZ["Azure AI Speech<br/>tuỳ chọn"]
    end

    APP --> MAPV
    APP --> TTSD
    GPS --> APP
    APP --> LOCAL
    MAPV -->|tải tile| OSM
    APP -->|lộ trình tour| OSRM
    APP -->|"REST, ẩn danh<br/>X-Guest-Session-Id"| API
    CAM -->|quét QR| LAND
    LAND -->|"nút Mở trong ứng dụng<br/>foodguide://poi/{id}"| APP
    STAFF --> ADMIN
    ADMIN -->|"REST + JWT Bearer"| API
    ADMIN -->|tải tile| OSM
    API --> LAND
    API -->|EF Core| DB
    API --> FILES
    API -->|dịch tự động| GT
    API -.->|tạo MP3| AZ
```

## 4. Tech stack

| Layer | Technology |
| --- | --- |
| Visitor app | .NET MAUI (.NET 9), Android, iOS and Windows, ZXing.Net.Maui, Leaflet |
| Web API | ASP.NET Core (.NET 10), Entity Framework Core 9, Swagger |
| Admin dashboard | Blazor Server (.NET 10), Bootstrap, Leaflet |
| Database | SQLite |
| Testing and CI | xUnit API integration tests, Playwright Chromium dashboard tests, GitHub Actions |
| Other | BCrypt.Net (password hashing), GTranslate (translation), QRCoder (QR images), ngrok (public tunnel for testing) |

## 5. Project structure

```text
.
├── mobile-app/
│   ├── FoodGuideApp/          # Visitor app (pages, Models, Services, Platforms)
│   └── FoodGuideApp.slnx
├── WebAPI/
│   ├── Authentication/        # JWT token issuance and role/POI authorization
│   ├── Controllers/           # REST endpoints and the QR landing page
│   ├── Data/                  # EF Core DbContext and seeders
│   ├── Migrations/
│   ├── Models/                # Entities and DTOs
│   ├── Services/              # Translation, text-to-speech
│   └── wwwroot/               # Audio files and images
├── WebAdmin/
│   ├── Components/            # Blazor layout and pages
│   ├── Services/              # User session
│   └── wwwroot/
├── Shared/                    # Class library used by the API and dashboard (province/region catalog)
├── tests/
│   ├── WebAPI.Tests/          # API integration tests
│   └── e2e/                   # Playwright dashboard tests
├── tools/
│   └── update-real-db/        # Upserts the Vĩnh Khánh data into an existing database
└── docs/                      # PRD, design diagrams, roadmap
```

## 6. Getting started

### Prerequisites

- .NET 10 SDK for the Web API and admin dashboard.
- .NET 9 SDK with the .NET MAUI workload for the visitor app (for example, through Visual Studio).
- An Android device or emulator to try the Android features.
- [ngrok](https://ngrok.com/) (optional separate download) for testing on a physical phone.

Run all commands from the repository root.

### Step 1: Start the Web API

```powershell
dotnet run --project WebAPI/WebAPI.csproj --launch-profile WebAPI
```

The API listens on `http://localhost:5000` and applies pending migrations at startup. Swagger UI is at <http://localhost:5000/swagger>.

### Step 2: Start the admin dashboard

Keep the API running and open a second terminal:

```powershell
dotnet run --project WebAdmin/WebAdmin.csproj --launch-profile http
```

Open <http://localhost:5110> and sign in.

#### Accounts

Before starting the Web API for the first time, set the initial admin password using .NET user secrets (replace `<password>` with your own password):

```powershell
dotnet user-secrets set "SeedAdmin:Password" "<password>" --project WebAPI/WebAPI.csproj
```

On startup, the API creates the `admin` account with that password (or replaces the legacy placeholder password on an existing database). You can override the default username `admin` by setting `SeedAdmin:Username`.

Once signed in as an Admin on the dashboard (`/users`) or with a bearer token on `POST /api/Auth/register`, you can create additional `Admin` or `Staff` accounts (set `poiId` for `Staff` to the POI they manage).

#### Using a new database

The database is not included in the repository. On first run (or if you delete `WebAPI/FoodGuide.db`), the API creates a new one with the "Phố ẩm thực Vĩnh Khánh" food area (District 4, Ho Chi Minh City; 80 m geofence) and its seven food stalls, each stall with a 25 m geofence. The area and the stalls have narration in all six supported languages (`vi`, `en`, `zh`, `ko`, `ja`, `fr`), plus a tour that visits the seven stalls in order: about 740 m on the walking route the app draws (the admin Tour page shows a straight-line estimate of about 550 m). Stall coordinates are approximate.

### Step 3: Expose the API with ngrok

Use a tunnel if your phone cannot reach the local API for app testing or QR links. Download [ngrok](https://ngrok.com/) separately and run:

```powershell
ngrok http 5000
```

Copy the HTTPS forwarding URL, then:

1. Build the visitor app with `-p:ApiBaseUrl=<your-ngrok-url>`.
2. Set `PublicBaseUrl` for the Web API using an environment variable (`PublicBaseUrl=<your-ngrok-url>`) or user secrets (`dotnet user-secrets set PublicBaseUrl <your-ngrok-url> --project WebAPI`). User secrets load only in the `Development` environment, which the `WebAPI` launch profile in [launchSettings.json](WebAPI/Properties/launchSettings.json) sets.
3. Restart the API and rebuild the app.

Both values should point to your own tunnel.

### Step 4: Run the visitor app

The API base URL is embedded at build time via the `ApiBaseUrl` MSBuild property in [FoodGuideApp.csproj](mobile-app/FoodGuideApp/FoodGuideApp.csproj):

| Target | Default API base URL |
| --- | --- |
| Windows on the development machine | `http://localhost:5000` |
| Android emulator | `http://10.0.2.2:5000` |
| iOS | `http://localhost:5000` |
| Physical Android or iOS device | Override with `-p:ApiBaseUrl=<reachable-api-url>` |

Open [FoodGuideApp.slnx](mobile-app/FoodGuideApp.slnx), select a target, and run. Grant location permission for geofence narration and camera permission for QR scanning.

### iOS unsigned IPA

1. In GitHub Actions, open **iOS unsigned IPA**, select **Run workflow**, and enter an `api_base_url` reachable from the iPhone. The workflow also runs on pushes of `v*` tags and pull requests that change the mobile app or the workflow. Without an override, the iOS build uses `http://localhost:5000`, which points to the device itself on an iPhone. A local macOS build accepts `-p:ApiBaseUrl=<reachable-api-url>`. [iOS workflow](.github/workflows/ios-ipa.yml)
2. Download the **FoodGuideApp-unsigned-ipa** artifact and extract `FoodGuideApp-unsigned.ipa`.
3. Sign the IPA with an Apple signing identity and provisioning profile before installing it on an iPhone.

### Running tests

Run the Web API integration test suite:

```powershell
dotnet test FoodGuide.Tests.slnx
```

The Playwright suite uses Chromium phone and laptop viewports to check dashboard navigation, accessibility, and workflows such as signing in and reordering tour stops. It starts the API and dashboard with a temporary SQLite database. [Playwright setup](tests/e2e/README.md)

GitHub Actions builds the API, tests, and dashboard, runs the .NET suite, and reports Web API line coverage for pushes to `main` or `develop` and pull requests targeting either branch. [CI workflow](.github/workflows/ci.yml)

## 7. Configuration

| Setting | Where | Purpose |
| --- | --- | --- |
| `ApiBaseUrl` (MSBuild property) | [FoodGuideApp.csproj](mobile-app/FoodGuideApp/FoodGuideApp.csproj) (override via `-p:ApiBaseUrl=...`) | API address embedded in the app at build time (`http://10.0.2.2:5000` on Android, `http://localhost:5000` on iOS and Windows by default) |
| `PublicBaseUrl` | [WebAPI/appsettings.json](WebAPI/appsettings.json) (override via env var `PublicBaseUrl` or `dotnet user-secrets` in `Development`) | Public address encoded in QR codes. Empty by default (falls back to the request origin) |
| `AppDownloadUrl` | [WebAPI/appsettings.json](WebAPI/appsettings.json) (override via env var `AppDownloadUrl` or `dotnet user-secrets` in `Development`) | Download link on the landing page. Empty by default (falls back to `#`) |
| `ConnectionStrings:DefaultConnection` | [WebAPI/appsettings.json](WebAPI/appsettings.json) | SQLite database location |
| `Jwt:Key` | `dotnet user-secrets` in `Development` or env var `Jwt__Key` | Signing key for JWT bearer tokens (at least 32 UTF-8 bytes). Required outside `Development`; `Development` generates a temporary key if omitted |
| `Jwt:LifetimeMinutes` | Configuration or env var `Jwt__LifetimeMinutes` | JWT token lifetime in minutes (defaults to `480`, must be greater than `0`) |
| `SeedAdmin:Username`, `SeedAdmin:Password` | `dotnet user-secrets` in `Development` or env vars `SeedAdmin__Username`, `SeedAdmin__Password` | Initial admin account seeded at startup when `SeedAdmin:Password` is set (`SeedAdmin:Username` defaults to `admin`) |
| `Cors:AllowedOrigins` | [WebAPI/appsettings.json](WebAPI/appsettings.json) (override via env var `Cors__AllowedOrigins__0`, etc.) | Allowed absolute HTTP/HTTPS origins for CORS (defaults to `["http://localhost:5110"]`) |
| `Api:BaseUrl` | [WebAdmin/appsettings.json](WebAdmin/appsettings.json) (override via env var `Api__BaseUrl`) | API address used by the dashboard (defaults to `http://localhost:5000`) |

### Server text-to-speech

The API can create MP3 narration with Azure AI Speech, which the visitor app plays in preference to the phone's voice. Create a Speech resource and store its key outside the repository.

```powershell
dotnet user-secrets set "AzureTts:Key" "<key>" --project WebAPI/WebAPI.csproj
dotnet user-secrets set "AzureTts:Region" "<region>" --project WebAPI/WebAPI.csproj
```

Outside `Development`, use the env vars `AzureTts__Key` and `AzureTts__Region`. The region defaults to `eastasia`. Voices can be changed with `AzureTts:Voices:{language}` (defaults exist for `vi`, `en`, `zh`, `ko`, `ja`, `fr`). The API creates `WebAPI/wwwroot/audio/tts-cache/` on first successful synthesis, reuses MP3s by text and voice, and shares in-progress generation for identical requests. Requests that need audio return `503` when synthesis is unavailable, including when the key is missing.

## 8. API reference

Swagger UI lists request and response schemas.

### API access and roles

Protected endpoints require a JWT bearer token from `POST /api/Auth/login`. The API checks the account's active status, role, and assigned POI against the database on every authenticated request.

| Access | Endpoints |
| --- | --- |
| Public | Login (`POST /api/Auth/login`), POI reads, tour and language lists, translations by POI, narration audio, QR reads, `/p/{poiId}`, analytics and usage event ingestion, static files, Swagger |
| Admin or Staff (assigned POI only) | POI update and image upload, translation save and delete, TTS generation, audio queue enqueue |
| Admin only | POI create and delete, tour and language writes, account management (`/api/Auth/register`, `/api/Auth/users`, `/api/Auth/users/{id}/toggle`), analytics, monitoring and usage reports, translation statistics, audio queue status |

### Endpoints

| Group | Method and path | Description |
| --- | --- | --- |
| POI | `GET /api/Poi`, `GET /api/Poi/{id}` | List or read POIs |
| | `POST /api/Poi`, `PUT /api/Poi/{id}`, `DELETE /api/Poi/{id}` | Create, update, delete |
| | `POST /api/Poi/{id}/upload-image` | Upload a POI image |
| Tour | `GET /api/Tour`, `POST /api/Tour` | List or create tours |
| | `PUT /api/Tour/{id}`, `DELETE /api/Tour/{id}` | Update or delete a tour |
| Translation | `GET /api/Translation/{poiId}` | Narration for a POI |
| | `GET /api/Translation/stats` | Counts matching `tts_{poiId}_{language}.mp3` files on disk by language |
| | `POST /api/Translation` | Save narration. Vietnamese triggers retranslation into the other configured languages. Other source languages fill missing translations only |
| | `DELETE /api/Translation/{id}` | Delete a translation |
| Language | `GET /api/Language`, `POST /api/Language`, `DELETE /api/Language/{id}` | Manage supported languages |
| Auth | `POST /api/Auth/login`, `POST /api/Auth/register` | Sign in, create an account |
| | `GET /api/Auth/users`, `PUT /api/Auth/users/{id}/toggle` | List, lock, or unlock accounts |
| QR | `GET /api/Qr/settings` | Public URL and deep link settings |
| | `GET /api/Qr/{poiId}` | QR image for the landing page |
| | `GET /api/Qr/{poiId}/deep-link` | QR image for the app deep link |
| | `GET /api/Qr/{poiId}/metadata` | All QR links for a POI |
| Landing | `GET /p/{poiId}` | Public POI page |
| TTS | `POST /api/Tts/generate` | Insert narration text for a POI and language if it is missing |
| Audio | `GET /api/Audio/{poiId}/{language}` | Serve cached or newly synthesized MP3 narration for an active POI. Supports byte ranges and returns `404` for missing narration or `503` when audio is unavailable |
| Audio queue | `POST /api/AudioQueue/enqueue`, `GET /api/AudioQueue/status` | Generate or reuse cached audio for submitted text, or report the number of in-progress generation jobs |
| Analytics | `POST /api/Analytics/event` | Record an anonymous event such as a listen, geofence entry, or location sample |
| | `GET /api/Analytics/{report}` | Reports: `summary`, `active-users`, `top-pois`, `avg-duration`, `heatmap`, `routes`, `trend`, `events` |
| Usage | `POST /api/Usage/events`, `GET /api/Usage/summary` | Submit usage events such as app opens and QR scans, or retrieve the admin summary |
| Monitoring | `GET /api/Monitoring/summary`, `GET /api/Monitoring/weekly` | Dashboard metrics |

## 9. Database

```mermaid
erDiagram
    Poi ||--o{ Translation : has
    Poi ||--o{ AudioFile : has
    Poi ||--o{ TourPoi : "appears in"
    Tour ||--o{ TourPoi : contains
    Poi |o..o{ AdminUser : "assigned to"
    Poi |o..o{ AnalyticsEvent : "referenced by"
```

| Table | Contents |
| --- | --- |
| `Pois` | Name, description, image, coordinates, geofence radius, active flag |
| `Translations` | Narration text per POI and language |
| `AudioFiles` | Audio file path per POI and language (in the schema; the code does not write to it yet) |
| `Tours`, `TourPois` | Tours and the ordered POIs in each |
| `SupportedLanguages` | Language code, name, voice name |
| `AdminUsers` | Username, password hash, role, assigned POI, active flag |
| `AnalyticsEvents` | Anonymous listening, geofence, and location events |
| `AppUsageEvents` | App opens, QR scans, and other usage events |

## 10. Design diagrams

All design diagrams are in [docs/diagrams.md](docs/diagrams.md). They are drawn in Mermaid from the current code and labelled in Vietnamese:

- Overall architecture
- Use cases (Visitor, Staff, Admin)
- Activity: geofence to automatic narration
- Sequences: visitor app, QR scan and deep link, admin dashboard
- Entity relationship diagram (ERD)

The full product description, with feature acceptance criteria and a field test checklist, is in [docs/PRD.md](docs/PRD.md).

## 11. Demo

### Screenshots

Admin dashboard (Blazor Server). The screenshots use the seeded Vĩnh Khánh data (Duyệt dữ liệu, Thống kê and Tài khoản also show a few demo places added by the capture script); the map tiles are blank because the capture machine was offline.

| | |
| --- | --- |
| ![Tổng quan](docs/images/screenshots/admin-home.png)<br>**Tổng quan** — entry point to every module | ![Điểm đến](docs/images/screenshots/admin-pois-laptop.png)<br>**Điểm đến** — a food area and its seven stalls, with map |
| ![Nội dung thuyết minh](docs/images/screenshots/admin-translations.png)<br>**Nội dung thuyết minh** — narration text in 6 languages | ![Audio](docs/images/screenshots/admin-audio.png)<br>**Audio** — playback and server MP3 state per POI and language |
| ![Tour](docs/images/screenshots/admin-tours-laptop.png)<br>**Tour** — ordered stops and route preview | ![Mã QR](docs/images/screenshots/admin-qr.png)<br>**Mã QR** — printable code per POI |
| ![Duyệt dữ liệu](docs/images/screenshots/admin-review.png)<br>**Duyệt dữ liệu** — review imported POIs | ![Thống kê](docs/images/screenshots/admin-analytics.png)<br>**Thống kê** — listens by province and hour |
| ![Giám sát](docs/images/screenshots/admin-monitoring.png)<br>**Giám sát** — service health and API latency | ![Tài khoản](docs/images/screenshots/admin-users.png)<br>**Tài khoản** — who manages which area |

On a phone the dashboard switches to a bottom navigation bar:

| Điểm đến | Tour |
| --- | --- |
| <img src="docs/images/screenshots/admin-pois-phone.png" alt="Admin: POI management on a phone" width="260"> | <img src="docs/images/screenshots/admin-tours-phone.png" alt="Admin: tours on a phone" width="260"> |

Visitor app (.NET MAUI):

| | |
| --- | --- |
| <img src="docs/images/screenshots/app-map.png" alt="Visitor app: map and nearest POI" width="300"> | <img src="docs/images/screenshots/app-narrating.png" alt="Visitor app: narration in progress" width="300"> |

<img src="docs/images/screenshots/app-tour.png" alt="Vĩnh Khánh tour map with a walking route and seven numbered stops" width="300">

To try the main flow:

1. Start the API and admin dashboard.
2. Create a POI and enter its narration on the translations page.
3. Open the QR page and scan the landing page code with a phone that can reach the public API address.
4. In the visitor app, enter the POI's geofence while tracking to hear the narration, or open the POI and tap **Nghe thuyết minh**.

## 12. Troubleshooting

| Problem | What to check |
| --- | --- |
| App shows missing or stale POIs or tours | The API is running and the app was built with an `ApiBaseUrl` matching your target. The app falls back to cached POIs and tours when the API is unreachable |
| QR code opens the wrong address | `PublicBaseUrl` matches the current ngrok URL; restart the API |
| Dashboard cannot load data | The API is on port 5000, or update `Api:BaseUrl` in [WebAdmin/appsettings.json](WebAdmin/appsettings.json) (or set `Api__BaseUrl`) |
| Cannot sign in | See [Accounts](#accounts) |
| Auto-translation returns the original text | The machine needs internet access; the translation service may be unavailable |
| No narration in a language | Configure [server text-to-speech](#server-text-to-speech), or install that language's text-to-speech voice on the device |

## 13. Limitations and future work

**Current limitations**

- The visitor app's `ApiBaseUrl` is embedded at build time, so changing it requires rebuilding the app.
- The QR landing page presents narration as text.
- Offline browsing depends on a previous successful POI and tour download. Map tiles and live OSRM routes depend on external services.
- Server MP3 synthesis requires Azure AI Speech credentials. Offline narration uses available text and the device’s installed text-to-speech voices.
- The iOS workflow produces an unsigned IPA that requires signing before device installation.

**Suggested next steps**

- Read the narration aloud on the QR landing page.
