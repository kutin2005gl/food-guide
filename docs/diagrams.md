# Sơ đồ thiết kế: Food Guide

Các sơ đồ dưới đây được vẽ lại từ **code hiện tại** (WebAPI, WebAdmin, app MAUI), nên khớp với implementation. Sơ đồ cũ từ giai đoạn thiết kế không còn dùng. Mô tả sản phẩm đầy đủ ở [PRD.md](PRD.md).

Mục lục:

1. [Kiến trúc tổng thể](#1-kiến-trúc-tổng-thể)
2. [Use case](#2-use-case)
3. [Activity: geofence → tự thuyết minh](#3-activity-geofence--tự-thuyết-minh)
4. [Sequence: app khách](#4-sequence-app-khách)
5. [Sequence: quét QR và deep link](#5-sequence-quét-qr-và-deep-link)
6. [Sequence: quản trị (WebAdmin)](#6-sequence-quản-trị-webadmin)
7. [ERD: cơ sở dữ liệu](#7-erd-cơ-sở-dữ-liệu)

## 1. Kiến trúc tổng thể

Ba ứng dụng dùng chung một Web API. App khách lấy MP3 thuyết minh từ API (Azure AI Speech, tuỳ chọn) và dùng TTS của thiết bị khi không tải hoặc không phát được MP3.

```mermaid
flowchart LR
    subgraph PHONE["Điện thoại khách"]
        APP["App khách<br/>.NET MAUI"]
        MAPV["Bản đồ Leaflet<br/>trong WebView"]
        TTSD["TTS của thiết bị<br/>(dự phòng)"]
        LOCAL[("Preferences +<br/>poi-cache.json")]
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
        GT["Google Translate<br/>qua GTranslate"]
        AZ["Azure AI Speech<br/>tuỳ chọn"]
    end

    APP --> MAPV
    APP --> TTSD
    APP --> LOCAL
    MAPV -->|tải tile| OSM
    APP -->|"REST, ẩn danh<br/>X-Guest-Session-Id"| API
    APP -->|"GET /api/Audio/{poiId}/{lang}"| API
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

## 2. Use case

Actor lấy theo role thật trong code: khách không có tài khoản; tài khoản chỉ có `Admin` và `Staff`. Staff chỉ sửa được **một POI được gán** (`AdminUser.PoiId`). Admin có mọi quyền của Staff.

```mermaid
flowchart LR
    KHACH["Khách tham quan<br/>không cần tài khoản"]
    STAFF["Staff<br/>chủ quầy, gán 1 POI"]
    ADMIN["Admin"]

    subgraph APPK["App khách"]
        U1(["Xem bản đồ và POI gần nhất"])
        U2(["Bật / dừng theo dõi GPS"])
        U3(["Nghe thuyết minh tự động<br/>khi vào geofence"])
        U4(["Xem danh sách và chi tiết POI"])
        U5(["Nghe lại / dừng thuyết minh"])
        U6(["Quét QR để mở POI"])
        U7(["Mở deep link foodguide://poi/id"])
        U8(["Xem tour và điểm trong tour"])
        U9(["Đổi ngôn ngữ: 6 thứ tiếng"])
    end

    subgraph WEBP["Web công khai"]
        U10(["Mở landing page /p/id<br/>bằng camera điện thoại"])
    end

    subgraph WEBA["WebAdmin"]
        S1(["Đăng nhập / đăng xuất"])
        S2(["Sửa POI và ảnh của POI được gán"])
        S3(["Soạn thuyết minh, tự dịch"])
        S4(["Nghe thử, đồng bộ nội dung audio"])
        S5(["Xem tour"])
        S6(["Xem và tải mã QR"])
        A1(["Tạo / xoá POI"])
        A2(["Tạo / sửa / xoá tour"])
        A3(["Quản lý ngôn ngữ"])
        A4(["Tạo, khoá, mở khoá tài khoản"])
        A5(["Xem thống kê và giám sát"])
    end

    KHACH --- U1 & U2 & U4 & U6 & U7 & U8 & U9 & U10
    U2 -.->|include| U3
    U4 -.->|extend| U5
    U6 -.->|include| U4
    STAFF --- S1 & S2 & S3 & S4 & S5 & S6
    ADMIN -->|"có mọi quyền của Staff"| STAFF
    ADMIN --- A1 & A2 & A3 & A4 & A5
```

## 3. Activity: geofence → tự thuyết minh

Luồng chính của app (`MainPage.xaml.cs` + `AudioQueueManager`). Các con số (4 s, 2 s, 30 s...) là hằng số trong code. Hàng chờ audio chạy trên một worker riêng, nên phát thuyết minh không chặn vòng lặp GPS.

```mermaid
flowchart TD
    START(["Khách bấm Bắt đầu theo dõi"]) --> PERM{"Đã cấp quyền vị trí?"}
    PERM -- Không --> DENY["Báo: Bạn chưa cấp quyền vị trí"] --> STOPPED
    PERM -- Có --> FG["Bật tem LIVE<br/>Android: foreground service<br/>iOS: cập nhật vị trí nền"]
    FG --> GPS["Lấy vị trí mới nhất từ dịch vụ theo dõi<br/>hoặc lấy GPS trực tiếp khi dịch vụ chưa chạy"]
    GPS --> HASLOC{"Có vị trí?"}
    HASLOC -- Không --> RETRY["Chờ 8 s<br/>sau 3 lần: báo GPS chưa ổn định"] --> CHECKSTOP
    HASLOC -- Có --> UI["Cập nhật vị trí, POI gần nhất trên bản đồ<br/>mỗi 15 s gửi analytics location"]
    UI --> DEB{"Đã qua 2 s<br/>từ lần kiểm trước?"}
    DEB -- Chưa --> WAIT
    DEB -- Rồi --> NEAR["Ngoài geofence, trong vùng báo gần của quán<br/>nếu thiếu NearRadiusMeters hợp lệ, dùng bán kính geofence + 50 m<br/>báo Bạn đang đến gần, tối đa 1 lần mỗi 20 s"]
    NEAR --> INSIDE["Tìm POI trong bán kính đang áp dụng<br/>ưu tiên Priority cao, rồi POI gần hơn"]
    INSIDE --> STABLE["Ổn định: POI mới phải dẫn đầu ≥ 2 s<br/>mới thay POI đang giữ"]
    STABLE --> HASPOI{"Đang ở trong<br/>geofence nào?"}
    HASPOI -- Không --> WAIT
    HASPOI -- Có --> TRIG{"Vừa mới bước vào<br/>và đã qua 30 s<br/>từ lần phát trước?"}
    TRIG -- Không --> WAIT
    TRIG -- Có --> EVT["Gửi analytics enter_poi"]
    EVT --> TEXT["Chọn text dự phòng: ngôn ngữ đang chọn<br/>→ tiếng Việt → bản dịch bất kỳ → Description"]
    TEXT --> ENQ{"Hàng chờ: đang phát đúng job này,<br/>trùng trong 10 s,<br/>hoặc vừa phát xong dưới 20 s?"}
    ENQ -- Có --> WAIT
    ENQ -- Không --> PLAY["Worker: bỏ job chờ quá 15 s hoặc không còn là POI hiện tại<br/>ưu tiên MP3 từ API, dùng TTS khi tải hoặc phát MP3 lỗi<br/>hiện tem ĐANG THUYẾT MINH + nút Dừng khi bắt đầu phát"]
    PLAY --> WAIT["Chờ 4 s"]
    WAIT --> CHECKSTOP{"Khách bấm<br/>Dừng theo dõi?"}
    CHECKSTOP -- Không --> GPS
    CHECKSTOP -- Có --> STOPPED(["Dừng audio, xoá hàng chờ,<br/>tắt dịch vụ theo dõi vị trí"])
```

## 4. Sequence: app khách

Từ lúc mở app tới khi nghe xong một POI. Sự kiện analytics dùng header `X-Guest-Session-Id` (GUID lưu trong Preferences).

```mermaid
sequenceDiagram
    autonumber
    actor K as Khách
    participant APP as App MAUI
    participant CACHE as poi-cache.json
    participant API as Web API
    participant DB as SQLite

    K->>APP: Mở app
    APP-)API: POST /api/usage/events (app_open)
    APP-)API: POST /api/analytics/event (app_open)
    alt Có mạng và API trả 200
        APP->>API: GET /api/poi
        API->>DB: POI đang hoạt động + Translations
        DB-->>API: Danh sách POI
        API-->>APP: PoiDto: toạ độ, bán kính, near radius, ảnh, bản dịch
        APP->>CACHE: Lưu bản mới nhất
    else Mất mạng hoặc API lỗi
        APP->>CACHE: Đọc POI đã lưu
        CACHE-->>APP: POI lần trước, nhãn (cache)
    end
    APP->>APP: Vẽ marker + vòng geofence lên bản đồ

    K->>APP: Bắt đầu theo dõi
    loop Mỗi khoảng 4 s
        APP->>APP: Lấy GPS, tìm POI gần nhất, kiểm geofence
        opt Mỗi 15 s
            APP-)API: POST /api/analytics/event (location)
            Note right of API: Server bỏ qua nếu cùng session<br/>gửi location dưới 30 s
        end
    end

    Note over APP: Vào geofence POI X, ổn định 2 s, ngoài cooldown 30 s
    APP-)API: POST /api/analytics/event (enter_poi, poiId)
    APP->>API: GET /api/Audio/{poiId}/{lang}
    alt Tải và phát được MP3
        API-->>APP: MP3 thuyết minh
        APP->>APP: Phát MP3
    else Không tải hoặc không phát được MP3
        APP->>APP: Đọc bằng TTS của thiết bị
    end
    APP-->>K: Tem ĐANG THUYẾT MINH + nút Dừng
    opt Khách bấm Dừng
        K->>APP: Dừng
        APP->>APP: Huỷ phát
    end
    APP-->>K: Ẩn tem
    opt Đã phát ít nhất 1 s
        APP-)API: POST /api/analytics/event (listen, số giây đã nghe)
    end
```

## 5. Sequence: quét QR và deep link

Có ba cách vào một POI ngoài geofence: quét QR trong app, quét QR bằng camera thường (mở landing page), hoặc bấm deep link. Cả hai đường trong app đều kết thúc ở trang chi tiết POI; trang này **không tự phát**, khách bấm Nghe lại.

```mermaid
sequenceDiagram
    autonumber
    actor K as Khách
    participant CAM as Trình duyệt
    participant APP as App MAUI
    participant API as Web API

    alt Quét bằng app (nút Quét QR)
        K->>APP: Quét QR
        APP->>APP: Lấy poiId từ: số, POI:id,<br/>/p/id, /poi/id hoặc foodguide://poi/id
        APP->>API: GET /api/poi/{id}
        API-->>APP: PoiDto
        APP-)API: POST /api/usage/events (qr_scan, poiId)
    else Quét bằng camera thường
        K->>CAM: Quét QR landing
        CAM->>API: GET /p/{id}?lang=vi
        API-->>CAM: Trang HTML: tên, ảnh, thuyết minh, chọn ngôn ngữ
        K->>CAM: Bấm Mở trong ứng dụng
        CAM->>APP: foodguide://poi/{id}
        APP->>API: GET /api/poi/{id}
        API-->>APP: PoiDto
    end
    APP-->>K: Tab POI → trang chi tiết POI
    K->>APP: Bấm Nghe lại
    APP->>API: GET /api/Audio/{poiId}/{lang}
    APP->>APP: Phát MP3 hoặc dùng TTS dự phòng
    opt Đã phát ít nhất 1 s
        APP-)API: POST /api/analytics/event (listen, số giây đã nghe)
    end
```

## 6. Sequence: quản trị (WebAdmin)

WebAdmin **không dùng cookie**: token JWT nằm trong `UserSession` (bộ nhớ của circuit Blazor Server), nên tải lại trang là phải đăng nhập lại. Mỗi request có token, API đọc lại tài khoản trong DB để kiểm tra còn hoạt động, role và POI được gán.

```mermaid
sequenceDiagram
    autonumber
    actor U as Admin / Staff
    participant W as WebAdmin
    participant API as Web API
    participant DB as SQLite
    participant GT as Google Translate

    rect rgb(240, 248, 244)
    Note over U,DB: Đăng nhập
    U->>W: Nhập tài khoản, mật khẩu
    W->>API: POST /api/Auth/login
    API->>DB: Tìm AdminUser theo Username
    alt Sai mật khẩu hoặc tài khoản bị khoá
        API-->>W: 401 + thông báo tiếng Việt
        W-->>U: Hiện lỗi
    else Hợp lệ (BCrypt)
        API-->>W: JWT (sub = Id, mặc định 480 phút), Role, PoiId
        W->>W: UserSession.Login(token)
        W-->>U: Chuyển tới /pois
    end
    end

    rect rgb(248, 244, 236)
    Note over U,DB: Sửa POI (Admin hoặc Staff của POI đó)
    U->>W: Sửa thông tin POI
    W->>API: PUT /api/Poi/{id} + Bearer token
    API->>DB: Kiểm tra tài khoản còn hoạt động, đọc Role, PoiId
    alt Staff sửa POI không được gán
        API-->>W: 403 Forbidden
    else Được phép
        API->>DB: Lưu POI
        API-->>W: 200 + POI mới
    end
    opt Đổi ảnh
        W->>API: POST /api/Poi/{id}/upload-image (JPEG/PNG/WebP, tối đa 2 MB)
        API-->>W: imageUrl
    end
    end

    rect rgb(240, 244, 250)
    Note over U,GT: Soạn thuyết minh và tự dịch
    U->>W: Nhập text một ngôn ngữ
    W->>API: POST /api/Translation (poiId, language, text)
    API->>DB: Lưu bản gốc
    loop Mỗi ngôn ngữ khác trong SupportedLanguages
        API->>GT: Dịch text
        GT-->>API: Bản dịch (lỗi thì dùng text gốc)
        API->>DB: Lưu hoặc ghi đè Translation
    end
    API-->>W: Đã dịch xong
    end

    rect rgb(248, 240, 240)
    Note over U,DB: Quản lý tour (chỉ Admin)
    U->>W: Đặt tên, chọn POI theo thứ tự
    W->>API: POST /api/Tour hoặc PUT /api/Tour/{id}
    API->>DB: Kiểm tra mọi POI tồn tại, ghi TourPois với Order 1..n
    API-->>W: Tour + danh sách điểm
    U->>W: Xoá tour
    W->>API: DELETE /api/Tour/{id}
    API->>DB: Xoá mềm: IsActive = false
    end
```

## 7. ERD: cơ sở dữ liệu

Theo entity trong `WebAPI/Models/Entities` và migration snapshot. Đường liền là khoá ngoại thật (xoá POI thì xoá theo). Đường đứt là liên kết logic, **không có khoá ngoại** trong DB.

```mermaid
erDiagram
    Pois ||--o{ Translations : "có, xoá theo"
    Pois ||--o{ AudioFiles : "có, xoá theo"
    Pois ||--o{ TourPois : "nằm trong, xoá theo"
    Tours ||--o{ TourPois : "gồm, xoá theo"
    Pois |o..o{ AdminUsers : "Staff được gán"
    Pois |o..o{ AnalyticsEvents : "sự kiện về POI"
    SupportedLanguages |o..o{ Translations : "theo mã ngôn ngữ"

    Pois {
        int Id PK
        string Name
        string Description
        string ImagePath "có thể rỗng"
        double Latitude
        double Longitude
        double RadiusMeters "mặc định 30"
        bool IsActive
        datetime CreatedAt
    }
    Translations {
        int Id PK
        int PoiId FK
        string Language "vi, en, zh, ko, ja, fr"
        string Text "nội dung thuyết minh"
    }
    AudioFiles {
        int Id PK
        int PoiId FK
        string Language
        string FilePath "bảng chưa được code dùng"
        datetime GeneratedAt
    }
    Tours {
        int Id PK
        string Name
        string Description
        bool IsActive "xoá mềm"
        datetime CreatedAt
    }
    TourPois {
        int Id PK
        int TourId FK
        int PoiId FK
        int Order "thứ tự 1..n"
    }
    SupportedLanguages {
        int Id PK
        string Code
        string Name
        string VoiceName
    }
    AdminUsers {
        int Id PK
        string Username
        string PasswordHash "BCrypt"
        string FullName
        string Role "Admin hoặc Staff"
        int PoiId "không có FK"
        bool IsActive
        datetime CreatedAt
    }
    AnalyticsEvents {
        int Id PK
        string SessionId "guest session ẩn danh"
        string EventType "app_open, qr_scan, poi_listen, location_update, enter_poi"
        int PoiId "không có FK"
        double Latitude
        double Longitude
        int DurationSeconds
        datetime CreatedAt
    }
    AppUsageEvents {
        int Id PK
        string GuestSessionId
        string EventType "app_open, qr_scan"
        string EventValue "vd poiId"
        datetime CreatedAtUtc
    }
```

Ghi chú:

- `AudioFiles` có trong schema nhưng **code không ghi vào bảng này**. Audio do Azure tạo được cache dưới dạng file trong `wwwroot/audio/tts-cache/`, khoá theo hash của text + giọng.
- `AppUsageEvents` không liên kết bảng nào; `EventValue` chứa poiId dạng chuỗi khi là `qr_scan`.
- Trang Giám sát cộng sự kiện từ cả `AnalyticsEvents` lẫn `AppUsageEvents`.
