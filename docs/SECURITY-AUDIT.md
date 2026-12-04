# 47 — Kiểm thử bảo mật trước khi merge

Phạm vi gồm WebAPI, WebAdmin, trang QR công khai và phần gọi API của MAUI. Kiểm tra bằng mã nguồn, cấu hình và xUnit với SQLite trong bộ nhớ. Các bài kiểm thử Azure Speech dùng HTTP handler giả. Ma trận bên dưới ghi quyền theo mã nguồn và chỉ rõ phạm vi xUnit đã xác nhận.

## Tóm tắt phát hiện

| ID | Mức độ | Khu vực | Trạng thái |
| --- | --- | --- | --- |
| H-01 | High | WebAPI · upload ảnh POI có thể đưa nội dung chủ động lên cùng origin | Đã sửa và có xUnit |
| H-02 | High | WebAPI · đăng nhập thiếu giới hạn và có chênh lệch kiểm tra BCrypt | Đã sửa và có xUnit |
| H-03 | High | WebAPI · ghi analytics/usage ẩn danh thiếu ngân sách tài nguyên | Đã sửa và có xUnit |
| H-04 | High | WebAPI · tổng hợp Audio tốn phí thiếu ngân sách gọi nhà cung cấp | Đã sửa và có xUnit |
| M-01 | Medium | WebAPI / WebAdmin · HTTPS, HSTS, Host và cấu hình reverse proxy | Đề xuất |
| M-02 | Medium | WebAPI · Swagger Production, thông báo lỗi DB và security headers | Đề xuất |
| M-03 | Medium | WebAPI · API khách vẫn trả dữ liệu POI không hoạt động | Đề xuất |
| M-04 | Medium | MAUI · cleartext toàn app và dữ liệu nhận dạng phiên trong vùng backup | Đề xuất |
| M-05 | Medium | WebAPI · thời gian lưu và tính toàn vẹn của telemetry khách | Đề xuất |
| L-01 | Low | WebAPI · hạn mức chuỗi, bán kính và quy trình đổi mật khẩu | Đề xuất |
| L-02 | Low | MAUI · deep link chấp nhận một số ID không hợp lệ | Đề xuất |

## Bằng chứng và xử lý

- **H-01.** Trước sửa, action đối chiếu MIME do client khai báo, chọn đuôi theo filename và ghi vào thư mục tĩnh. Staff có thể upload ảnh cho POI được gán. Static file middleware có thể phục vụ các định dạng chủ động tại cùng origin. Action giờ kiểm chữ ký JPEG, PNG hoặc WebP phù hợp MIME, chọn đuôi phía server, giới hạn file 2 MiB và công bố file sau khi ghi xong. Đường dẫn ảnh POI chỉ phục vụ đuôi raster được phép và gắn `X-Content-Type-Options: nosniff` cho ảnh cũ lẫn mới. xUnit kiểm tra URL và MIME chuẩn của PNG có filename khác đuôi, từ chối dữ liệu văn bản, giữ đường dẫn ảnh trước đó và trả 404 cho tài liệu trong thư mục ảnh. `WebAPI/Controllers/PoiController.cs:81`, `WebAPI/Program.cs:85`, `tests/WebAPI.Tests/PoiCrudTests.cs:38`.
- **H-02.** Trước sửa, login tra DB rồi chỉ chạy BCrypt nếu có tài khoản. Tên không tồn tại và mật khẩu sai đã có cùng nội dung 401, song còn khác biệt công việc xử lý. Login giờ dùng hash BCrypt giả được sinh trong bộ nhớ cho tên chưa tồn tại, giới hạn body 4 KiB và áp cửa sổ một phút với 10 lượt theo IP và 120 lượt chung mỗi tiến trình. Hết hạn mức trả 429. xUnit xác nhận ngân sách mỗi nguồn và test login hiện có kiểm tra nội dung phản hồi với mật khẩu sai, tên chưa tồn tại và hash lỗi. Bộ test quyền dùng host riêng cho mỗi ca để độc lập hạn mức. `WebAPI/Controllers/AuthController.cs:19`, `WebAPI/Authentication/RequestLimits.cs:18`, `tests/WebAPI.Tests/RequestLimitTests.cs:20`, `tests/WebAPI.Tests/AuthorizationTests.cs:256`.
- **H-03.** Usage ghi một hàng cho mỗi event hợp lệ. Analytics có khoảng cách 30 giây cho event vị trí theo mã phiên do khách gửi, còn các event khác đi thẳng tới ghi DB. Mỗi route hiện có ngân sách riêng 60 lượt theo IP và 600 lượt chung mỗi phút mỗi tiến trình, body tối đa 4 KiB. Usage giới hạn chuỗi tên, giá trị và mã phiên trong header. xUnit xác nhận policy được gắn vào cả hai action và cấp hạn mức độc lập cho nguồn thứ hai. `WebAPI/Controllers/AnalyticsController.cs:28`, `WebAPI/Controllers/UsageController.cs:23`, `WebAPI/Authentication/RequestLimits.cs:18`, `tests/WebAPI.Tests/RequestLimitTests.cs:20`.
- **H-04.** Audio GET công khai chỉ lấy lời thuyết minh đã lưu của POI hoạt động. Cache theo nội dung, locale và voice, và gộp các yêu cầu trùng khoá. Cache miss đi tới Azure. AudioQueue cho phép POI editor gửi lời thuyết minh; Tts/generate chỉ lưu bản dịch thiếu. Trước sửa có một slot gọi Azure tại một thời điểm nhưng số job chờ và lần gọi trong một giờ chưa có giới hạn. Hai đường Audio dùng chung tối đa 16 job đang xử lý hoặc chờ, 5.000 ký tự mỗi lời thuyết minh và mặc định 120 lượt gọi nhà cung cấp mỗi giờ mỗi tiến trình. `AzureTts:MaxRequestsPerHour` cho phép chỉnh ngân sách. Lượt trả từ cache tránh ngân sách gọi Azure. xUnit với ngân sách một lượt nhận MP3 đầu tiên, nhận 503 khi cần tổng hợp nội dung khác và tiếp tục đọc MP3 đã cache. `WebAPI/Controllers/AudioController.cs:13`, `WebAPI/Controllers/AudioQueueController.cs:14`, `WebAPI/Controllers/TtsController.cs:57`, `WebAPI/Services/AudioCacheService.cs:16`, `tests/WebAPI.Tests/AudioTests.cs:125`.
- **M-01.** Cả hai ứng dụng để `AllowedHosts` là wildcard và chưa cấu hình HTTPS/HSTS trong pipeline. WebAdmin chấp nhận API URI HTTP và mặc định dùng loopback. QR rơi về Scheme/Host của request khi thiếu `PublicBaseUrl`. Xác nhận điểm kết thúc TLS, host công khai, cấu hình HSTS, whitelist Host và danh sách proxy tin cậy trước khi mở Production. Hạn mức theo IP hiện dùng địa chỉ kết nối, nên khách qua cùng proxy sẽ dùng chung hạn mức nếu lớp triển khai chưa chuyển tiếp địa chỉ tin cậy. `WebAPI/appsettings.json:8`, `WebAPI/Controllers/QrController.cs:96`, `WebAdmin/Program.cs:6`, `WebAdmin/appsettings.json:8`.
- **M-02.** Swagger và Swagger UI được đăng ký vô điều kiện. Tts/generate gửi `ex.Message` của lỗi DB cho POI editor. Trang QR chưa có CSP hoặc chính sách chống framing ở middleware. WebAdmin bật antiforgery và lưu bearer trong dịch vụ scoped của circuit. Đề xuất giới hạn Swagger ở môi trường quản trị, trả mã lỗi chung cho client, ghi chi tiết phía server và đặt chính sách header ở lớp phục vụ HTTP. `WebAPI/Program.cs:83`, `WebAPI/Controllers/TtsController.cs:67`, `WebAPI/Controllers/PublicPoiController.cs:163`, `WebAdmin/Services/UserSession.cs:9`, `WebAdmin/Program.cs:28`.
- **M-03.** Danh sách POI, trang `/p/{poiId}` và Audio GET lọc `IsActive`, còn POI chi tiết, Translation GET và các route QR theo ID lọc theo ID hoặc truy vấn trực tiếp bản dịch. Nếu POI ngừng hoạt động có nghĩa là rút nội dung khỏi khách, cần áp cùng điều kiện công bố lên những hàm đọc còn lại. `WebAPI/Controllers/PoiController.cs:32`, `WebAPI/Controllers/PoiController.cs:47`, `WebAPI/Controllers/TranslationController.cs:26`, `WebAPI/Controllers/QrController.cs:36`, `WebAPI/Controllers/PublicPoiController.cs:110`.
- **M-04.** MAUI mặc định trỏ HTTP vào emulator/loopback, Android cho cleartext và backup, iOS bật ngoại lệ ATS rộng. App giữ mã phiên khách trong Preferences, cache danh mục trong AppDataDirectory và gửi vị trí qua analytics. Không tìm thấy credential Azure, JWT hoặc ngrok trong nguồn app. Đề xuất cấu hình HTTPS cho Release, chỉ mở ngoại lệ phát triển cục bộ và rà lại chính sách backup của mã phiên. `mobile-app/FoodGuideApp/FoodGuideApp.csproj:24`, `mobile-app/FoodGuideApp/Platforms/Android/AndroidManifest.xml:15`, `mobile-app/FoodGuideApp/Platforms/iOS/Info.plist:20`, `mobile-app/FoodGuideApp/Services/GuestSessionService.cs:11`, `mobile-app/FoodGuideApp/Services/AnalyticsService.cs:30`, `mobile-app/FoodGuideApp/Services/JsonFileCache.cs:18`.
- **M-05.** Mã phiên khách là tín hiệu phân tích do client khai báo. Ghi telemetry vẫn công khai trong hạn mức, và thống kê Usage lấy toàn bộ hàng trong cửa sổ tối đa 90 ngày vào bộ nhớ. Cần xác định thời hạn lưu tọa độ, tổng hợp hoặc xoá theo chính sách dữ liệu, và áp quota chung ở lớp triển khai nếu chạy nhiều instance. Cân nhắc quota Azure và chính sách dọn cache theo cùng cách. `WebAPI/Controllers/AnalyticsController.cs:44`, `WebAPI/Controllers/AnalyticsController.cs:360`, `WebAPI/Controllers/UsageController.cs:49`, `WebAPI/Services/AudioCacheService.cs:16`.
- **L-01.** POI đã kiểm tra vĩ độ, kinh độ và bán kính âm bằng DataAnnotations, với xUnit cho các mẫu ngoài khoảng. Bán kính hiện cho phép tới `double.MaxValue`; chuỗi tên, mô tả và bản dịch thiếu giới hạn nghiệp vụ. Auth có đăng ký, đăng nhập, danh sách và toggle, chưa có route đổi mật khẩu hoặc thu hồi theo lần đổi mật khẩu. Đề xuất xác định giới hạn thực tế và luồng đổi mật khẩu có xác minh và thu hồi phiên. `WebAPI/Controllers/PoiController.cs:296`, `WebAPI/Controllers/TranslationController.cs:190`, `WebAPI/Controllers/AuthController.cs:22`, `tests/WebAPI.Tests/PoiCrudTests.cs:111`.
- **L-02.** Deep link kiểm scheme, host và chuyển path thành `int`, vì vậy chữ và giá trị tràn sẽ bị loại. Luồng phân tích app link còn nhận số âm hoặc 0 và chuyển tới route API dựa trên ID số. Luồng QR scanner đã kiểm tra ID dương. Đề xuất thống nhất một bộ phân tích ID dương cho hai luồng. `mobile-app/FoodGuideApp/App.xaml.cs:112`, `mobile-app/FoodGuideApp/QrScannerPage.xaml.cs:44`, `mobile-app/FoodGuideApp/Services/PoiNavigationService.cs:8`.

## Checklist

| Mục | Kết luận | Bằng chứng |
| --- | --- | --- |
| 1 · AuthN | FINDING H-02, L-01 | HS256, chữ ký, issuer, audience, thời hạn và zero clock skew được cấu hình. Startup ngoài Development yêu cầu key ít nhất 32 byte UTF-8. Development tạo key ngẫu nhiên khi thiếu. Mật khẩu tạo mới và seed dùng BCrypt. Test khởi động bao phủ key thiếu/ngắn. `WebAPI/Authentication/JwtTokens.cs:21`, `WebAPI/Authentication/JwtTokens.cs:50`, `WebAPI/Data/SeedAdmin.cs:33`, `tests/WebAPI.Tests/JwtConfigurationTests.cs:10`. |
| 2 · AuthZ | FINDING M-03 ở các đường đọc POI công khai | Route ghi và đọc nhạy cảm có fallback yêu cầu xác thực, role hoặc kiểm POI được giao. Role, POI và trạng thái tài khoản được nạp lại từ DB mỗi lần xác thực. Bảng dưới ghi phạm vi HTTP hiện có và các trường hợp suy ra từ policy. `WebAPI/Authentication/DashboardAuthentication.cs:28`, `WebAPI/Authentication/DashboardAuthentication.cs:36`, `tests/WebAPI.Tests/AuthorizationTests.cs:95`. |
| 3 · Input | FINDING H-01, L-01 | Kiểm kích thước tại request và multipart, mã định dạng từ chữ ký và MIME. Tên tệp gửi lên không được dùng để xây path. SVG nằm ngoài allowlist. Vĩ độ, kinh độ và bán kính âm có test. `WebAPI/Controllers/PoiController.cs:81`, `tests/WebAPI.Tests/PoiCrudTests.cs:38`. |
| 4 · Injection/XSS | FINDING H-01, M-01 | Truy vấn SQL thủ công duy nhất dùng `ExecuteSqlInterpolatedAsync` với tham số. Trang QR encode tên, nội dung và thuộc tính, và chọn ngôn ngữ qua allowlist. Razor dashboard dùng text interpolation; `innerHTML` tìm thấy chỉ gán chuỗi rỗng. Giá trị Host đi vào URL qua fallback, các header phản hồi đã rà dùng giá trị cố định. `WebAPI/Data/AppDbContext.cs:22`, `WebAPI/Controllers/PublicPoiController.cs:171`, `WebAPI/Controllers/PublicPoiController.cs:221`, `WebAdmin/Components/Pages/Pois.razor:476`. |
| 5 · Tài nguyên | FINDING H-03, H-04, M-05 | Bổ sung hạn mức telemetry và ngân sách tạo MP3. SSML xây từ `XElement`; timeout nhà cung cấp là 20 giây. `WebAPI/Services/AzureSpeechProvider.cs:16`, `WebAPI/Services/AudioCacheService.cs:22`. |
| 6 · Cấu hình | FINDING M-01, M-02 | CORS dùng allowlist origin tuyệt đối được kiểm lúc khởi động, không cấp credentials. WebAdmin dùng antiforgery và chỉ đính bearer với API origin đã cấu hình. Kiểm Swagger Production từ pipeline, TLS/HSTS và cookie từ cấu hình; kiểm triển khai thực tế còn mở. `WebAPI/Program.cs:45`, `WebAPI/Program.cs:83`, `WebAdmin/Program.cs:28`, `WebAdmin/Services/DashboardApiClient.cs:30`, `tests/WebAPI.Tests/CorsTests.cs`. |
| 7 · Secret | PASS trong tập văn bản được quét | 163 commit, 105.292 dòng thay đổi và 397 tệp văn bản. Kết quả đã che giá trị ở mục bên dưới. |
| 8 · Thư viện | Chưa hoàn tất toàn bộ | NuGet feed sạch cho đồ thị restore WebAPI/WebAdmin và hai gói khai báo trực tiếp của MAUI; npm audit sạch. Đồ thị MAUI chuyển tiếp còn thiếu. |
| 9 · MAUI | FINDING M-04, L-02 | Kiểm config API, quyền cleartext/ATS, parser deep link, Preferences và cache cục bộ. Bằng chứng từ mã nguồn. |

## Ma trận endpoint × role

`Cho phép` biểu thị cổng authorization cho qua; payload, trạng thái POI, hạn mức và xác thực đăng nhập vẫn quyết định response cuối. Cột bearer không hợp lệ là kỳ vọng theo cấu hình chữ ký/hạn và middleware. xUnit hiện có bao phủ quyền ẩn danh, Staff ngoài POI, Admin, token còn hạn của tài khoản bị khoá và public allowlist; ma trận không biểu thị đã gửi JWT sửa chữ ký/hết hạn tới từng route.

| Endpoint | Khách không token | Staff đúng POI | Staff ngoài POI | Admin | Bearer hết hạn/sai chữ ký |
| --- | --- | --- | --- | --- | --- |
| POST /api/Auth/login | Cho phép | Cho phép | Cho phép | Cho phép | 401 |
| POST /api/Auth/register | 401 | 403 | 403 | Cho phép | 401 |
| GET /api/Auth/users | 401 | 403 | 403 | Cho phép | 401 |
| PUT /api/Auth/users/{id}/toggle | 401 | 403 | 403 | Cho phép | 401 |
| GET /api/Poi, /api/Poi/{id} | Cho phép | Cho phép | Cho phép | Cho phép | 401 |
| POST /api/Poi | 401 | 403 | 403 | Cho phép | 401 |
| PUT /api/Poi/{id} | 401 | Cho phép | 403 | Cho phép | 401 |
| DELETE /api/Poi/{id} | 401 | 403 | 403 | Cho phép | 401 |
| POST /api/Poi/{id}/upload-image | 401 | Cho phép | 403 | Cho phép | 401 |
| GET /api/Translation/{poiId} | Cho phép | Cho phép | Cho phép | Cho phép | 401 |
| GET /api/Translation/stats | 401 | 403 | 403 | Cho phép | 401 |
| POST /api/Translation | 401 | Cho phép | 403 | Cho phép | 401 |
| DELETE /api/Translation/{id} | 401 | Cho phép | 403 | Cho phép | 401 |
| POST /api/Tts/generate | 401 | Cho phép | 403 | Cho phép | 401 |
| POST /api/AudioQueue/enqueue | 401 | Cho phép | 403 | Cho phép | 401 |
| GET /api/AudioQueue/status | 401 | 403 | 403 | Cho phép | 401 |
| GET /api/Audio/{poiId}/{language} | Cho phép | Cho phép | Cho phép | Cho phép | 401 |
| GET /api/Tour | Cho phép | Cho phép | Cho phép | Cho phép | 401 |
| POST /api/Tour · PUT, DELETE /api/Tour/{id} | 401 | 403 | 403 | Cho phép | 401 |
| GET /api/Language | Cho phép | Cho phép | Cho phép | Cho phép | 401 |
| POST /api/Language · DELETE /api/Language/{id} | 401 | 403 | 403 | Cho phép | 401 |
| POST /api/Analytics/event | Cho phép | Cho phép | Cho phép | Cho phép | 401 |
| GET /api/Analytics/{active-users,top-pois,avg-duration,heatmap,routes,summary,trend,events} | 401 | 403 | 403 | Cho phép | 401 |
| GET /api/Monitoring/{summary,weekly} | 401 | 403 | 403 | Cho phép | 401 |
| POST /api/Usage/events | Cho phép | Cho phép | Cho phép | Cho phép | 401 |
| GET /api/Usage/summary | 401 | 403 | 403 | Cho phép | 401 |
| GET /api/Qr/settings, /api/Qr/{poiId}, /api/Qr/{poiId}/deep-link, /api/Qr/{poiId}/metadata, /p/{poiId} | Cho phép | Cho phép | Cho phép | Cho phép | 401 |

Bằng chứng thực thi ma trận nằm trong `tests/WebAPI.Tests/AuthorizationTests.cs:26`, `tests/WebAPI.Tests/AuthorizationTests.cs:95` và `tests/WebAPI.Tests/AuthorizationTests.cs:129`. Điều kiện bearer trên public route nằm ở `WebAPI/Program.cs:104`. Swagger và static files đi qua middleware riêng, ngoài bảng controller.

## Quét secret và thư viện

- `git log -p --all --no-ext-diff --no-textconv` và `git ls-files --cached --others --exclude-standard` qua bộ lọc chỉ in đường dẫn, mã commit, số dòng và loại ứng viên. Bộ lọc tìm Azure/API key, JWT, mật khẩu, ngrok authtoken, private key, access token, khóa cloud, chuỗi kết nối và BCrypt. Quét văn bản dưới quyền worktree, bỏ qua file nhị phân và file bị Git ignore. Không xác nhận secret Production trong tập dữ liệu này.
- Ứng viên lịch sử ở `07961d63fecd` gồm thông tin đăng nhập ví dụ trong `README.md` và hash seed placeholder tại `WebAPI/Data/AppDbContext.cs` cùng các migrations, chẳng hạn `WebAPI/Migrations/20260331154145_AddAdminUser.cs:33`. Ví dụ đăng nhập được thay trong `04d820b9a1d8`; `89e9a1b77573` chuyển seeding sang cấu hình và `WebAPI/Data/SeedAdmin.cs:37` thay hash placeholder khi cung cấp mật khẩu. Hai cấu hình Azure tại commit nhập dự án có key rỗng. Chuỗi kết nối hiện tại là đường dẫn SQLite. Các ứng viên còn lại thuộc fixture test, mẫu tài liệu hoặc tham chiếu tới tên cấu hình. Giá trị bí mật đều được lược bỏ.
- `dotnet list <csproj> package --vulnerable --include-transitive --no-restore` cho WebAPI, WebAdmin, Shared và MAUI đều bị từ chối đọc `NuGet.Config` của hồ sơ Windows. Thử lại với `--config` trỏ cấu hình tạm trong `../tmp-47` gặp cùng lỗi.
- Đối chiếu trực tiếp feed VulnerabilityInfo của NuGet.org cập nhật 2026-12-03 23:44 UTC với phiên bản đã resolve trong `project.assets.json`: WebAPI 51 gói và WebAdmin 2 gói, 0 advisory khớp. Shared không khai báo PackageReference. MAUI không có assets; hai gói trực tiếp `Microsoft.Extensions.Logging.Debug 9.0.0` và `ZXing.Net.Maui.Controls 0.6.0` có 0 advisory trong feed. [Feed NuGet.org](https://api.nuget.org/v3/vulnerabilities/index.json)
- `npm.cmd audit --prefix tests/e2e --no-update-notifier --loglevel error` kết thúc thành công với 0 lỗ hổng báo cáo.

## Lệnh và kết quả

| Lệnh hoặc kiểm tra | Kết quả |
| --- | --- |
| `dotnet test FoodGuide.Tests.slnx --no-restore` trước sửa | 81/81 đạt. Lần đầu lỗi tạo thư mục build; lần tiếp theo chạy đủ. |
| `dotnet build WebAPI/WebAPI.csproj --no-restore` sau sửa | Thành công, 0 lỗi và 0 cảnh báo. |
| `dotnet test FoodGuide.Tests.slnx --no-restore` sau sửa | 87/87 đạt. Lần chạy đầu phát hiện test quyền chia sẻ ngân sách login; đã dùng host riêng cho mỗi ca và chạy lại thành công. |
| `dotnet build WebAdmin/WebAdmin.csproj --no-restore` | Thành công, 0 lỗi. Cảnh báo NU1510 có sẵn cho `Microsoft.Extensions.Http`. |
| API Production tạm trên `127.0.0.1:5847` | Đã migrate và seed SQLite mới tại `../tmp-47` bằng cấu hình giả. Khởi động dừng vì Windows Event Log từ chối quyền ghi. Đã dừng tiến trình do lần kiểm tra mở. |
| `git diff --check` | Thành công. |

Schema, route và giao diện giữ nguyên. SQLite kiểm thử độc lập với cơ sở dữ liệu vận hành. Worktree để lead commit theo brief.

## Cần hỗ trợ

- Lead chạy NuGet CLI trên máy hoặc CI có quyền đọc cấu hình và có assets MAUI được restore. Cần chốt kết quả cho dependency chuyển tiếp trước khi phát hành app.
- Chạy smoke Production trên máy có quyền ghi Event Log hoặc cấu hình provider nội bộ phù hợp. Môi trường hiện tại chặn lệnh khởi động lại tiến trình tạm. Các kiểm tra HTTP của báo cáo hiện dựa vào xUnit TestServer.
- Xác nhận việc cấu hình TLS, Host allowlist, địa chỉ khách qua proxy và ngân sách Azure khi triển khai. Bảng quyền của JWT hết hạn hoặc sai chữ ký dựa trên cấu hình validation chung.
