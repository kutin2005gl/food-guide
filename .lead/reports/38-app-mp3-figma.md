## Report: 38-app-mp3-figma

### Thay đổi theo phần

| Phần | Tệp chính trong `mobile-app/FoodGuideApp` | Kết quả |
|---|---|---|
| 1 | `Services/NarrationPlaybackService.cs`, `Mp3Player.cs`, `AudioQueueManager.cs`, `MauiProgram.cs` và các điểm mở `PoiInfoPage` | Phát MP3 từ `GET /api/Audio/{poiId}/{lang}` cho geofence và nghe tay. Giới hạn tải 5 giây, chuyển sang TTS trên thiết bị khi mạng hoặc MP3 lỗi. Hai luồng dùng chung audio focus, hỗ trợ Dừng và đo thời gian nghe từ vị trí phát MP3 hoặc thời gian TTS. |
| 2 | `MainPage.xaml.cs`, `AppShell.xaml.cs`, `SettingsPage.xaml.cs`, `FoodGuideApp.csproj` | Đổi tâm bản đồ mặc định sang Vĩnh Khánh, Quận 4. Xóa `PoiDetailPage.xaml` và code-behind. Giữ `TourPoiDisplayItem.cs` vì chi tiết tour đang sử dụng. Trì hoãn tạo các trang tab và WebView, chuyển xử lý dữ liệu POI ra khỏi luồng UI và giảm cập nhật giao diện lặp khi nạp cài đặt. |
| 3a | `AppShell.xaml`, `AppShell.xaml.cs`, `App.xaml.cs`, `Resources/Styles/*` | Giao diện sáng, màu xanh `#00704a`, viền đậm, bóng cứng, nhãn tem. Tab Bản đồ, Quán ăn, Tour, Cài đặt dùng các route điều hướng hiện hành. |
| 3b | `MainPage.*`, `PoiListPage.*`, `PoiInfoPage.*`, `Services/PlaceMap.cs`, `PoiNavigationService.cs`, `PoiService.cs`, `LanguageManager.cs` | S3–S6 với bản đồ Leaflet, bật/tắt GPS, trạng thái gần nhất, QR, tiến độ MP3 tự ẩn khi dùng TTS, tìm kiếm, sắp xếp và thử lại. Chi tiết nhận POI thật từ các đường vào và hiển thị ngôn ngữ, ảnh, tọa độ, khoảng cách và bán kính theo dữ liệu có sẵn. |
| 3c | `SplashPage.*`, `LocationPermissionPage.*`, `TourPage.*`, `TourDetailPage.*`, `QrScannerPage.*`, `SettingsPage.*`, `Services/TourApiService.cs`, `Models/Tour*.cs`, `Resources/Splash/splash.svg`, `App.xaml.cs`, `FoodGuideApp.csproj` | Màn mở app, giải thích quyền trước lần đầu xin GPS, danh sách và chi tiết tour, lỗi tải vị trí điểm dừng, khung QR và đèn pin, cài đặt ngôn ngữ cùng thanh trượt và ô nhập bán kính. |

### Lệnh và kết quả

- `dotnet build <FoodGuideApp.csproj> --no-restore -f net9.0-android` với SDK 9.0.319, Android SDK/JDK ở `D:/Android`, đích `android-x64` và khóa ký debug tạm trong `../tmp-38`. Từng phần 1, 2, 3a, 3b và 3c đạt **0 lỗi**, lần lượt có 25, 25, 25, 18 và 11 cảnh báo. Build phần 1 và 2 chạy độc lập từ patch đã lưu. `apksigner verify --verbose` xác nhận APK có chữ ký v2/v3.
- `dotnet test tests/WebAPI.Tests --no-restore -m:2 -nr:false` với SDK .NET 10 đạt **71/71**, gồm các ca MP3 với nhà cung cấp thử nghiệm và 503 khi thiếu khóa. Dùng dữ liệu restore đã có vì NuGet của sandbox chặn đọc cấu hình người dùng.
- `dotnet build IosBindings.csproj --no-restore` đạt **0 lỗi, 0 cảnh báo** đối với trình phát iOS mới và các lớp nền iOS hiện có, biên dịch với thư viện tham chiếu `Microsoft.iOS` 26.0.9752. Publish IPA cần macOS và Xcode.
- API tạm cổng `5860`, dùng bản sao SQLite trong `../tmp-38/api`. `GET /api/poi` trả 7 quán, `GET /api/tour` trả 1 tour. `GET /api/Audio/{poiId}/vi` trả 503 trong môi trường test thiếu cấu hình Azure. Đã dừng API.
- Các patch cộng dồn nằm ở `../tmp-38/phan1.patch`, `phan2.patch`, `phan3a.patch`, `phan3b.patch` và `phan3c.patch`. Đã chạy `git apply --reverse --check` cho từng patch tại checkpoint tương ứng. Các tệp mới cũng được chép kèm ra thư mục `phan*-files`. Thay đổi để lại trên nhánh hiện tại cho lead commit.

### Đối chiếu thiết kế

- Đã mở component sheet, S1–S10, S5b, S8b và hai ảnh tổng luồng. Dùng tab bar gốc của Shell nên hình nền mục đang chọn và thanh hệ thống theo nền tảng.
- Kiểm tĩnh các cặp màu chữ mặc định trên nền giấy đạt 16,12:1 và chữ phụ đạt 6,64:1. Chữ trắng trên xanh đạt 6,15:1 và chữ trắng trên nền cảnh báo đạt 4,91:1.
- S3/S5/S6 sử dụng ảnh, khoảng cách và tọa độ thật. Địa chỉ riêng và chia sẻ quán được ẩn vì model/API hiện tại thiếu trường địa chỉ và luồng chia sẻ. S4 hiển thị Dừng và tiến độ MP3. Mẫu Figma còn có nút tạm dừng chưa được hỗ trợ trong luồng hiện tại.
- S7 ẩn hình xem trước lộ trình và thời gian đi bộ. S8/S8b dùng tọa độ quán thật, đường đứt đoạn được ghi là ước lượng và số mét là khoảng cách đường thẳng giữa các điểm dừng. Tình trạng lỗi và nút thử lại phản ánh kết quả tải dữ liệu.
- S1/S10 dùng phiên bản thực tế của app. S2 xuất hiện khi khách bật GPS lần đầu mà thiết bị chưa cấp quyền. S10 ẩn hai công tắc tự phát và vị trí nền độc lập vì app quản lý cả luồng qua công tắc GPS trên bản đồ.

### Cần hỗ trợ

- Sandbox chặn ADB hai lần khi nó tạo `\.android`. Chưa cài được APK trên AVD, nên chưa có ảnh S1–S10/S5b/S8b hoặc `TONG-HOP.mp4`. Các kiểm tra còn lại gồm phiên phát MP3 Azure thành công, fallback TTS trên thiết bị, Dừng, mất audio focus, phát nền, sự kiện nghe, quét QR, lưu bán kính và ANR khi mở nguội. [Ghi chú bằng chứng](../evidence/38/notes.md)
- IPA đầy đủ thuộc job `publish-ios`.
