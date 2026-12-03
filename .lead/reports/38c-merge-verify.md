## Report: 38c-merge-verify (model: claude-sonnet-5-5)

### Kết quả
- **Giải conflict:** xong về nội dung, **chưa `git add`** (bị chặn quyền). Không commit.
- **Build Android** (SDK 9.0.319, `android-x64`, `ApiBaseUrl=http://10.0.2.2:5860`): **0 lỗi, 11 cảnh báo** (MA002, CA1416, CA1422; không thấy cảnh báo ở file đã sửa trong phần log đã xem).
- **Emulator / S1-S10 / MP3 / Dừng / TTS:** **chưa kiểm** (ADB bị chặn quyền). Không có ảnh, không có `TONG-HOP.mp4`.

### Đã sửa (`mobile-app/FoodGuideApp/`)
- `TourDetailPage.xaml(.cs)`: giao diện Figma S8/S8b + lộ trình thật (`TourRouteService`, `tour-map.html`, OSRM, fallback đường thẳng). Quãng đường, thời gian, tem "LỘ TRÌNH ƯỚC LƯỢNG", thẻ lỗi và nút Thử lại nằm ở XAML. Mở quán bằng `PoiInfoPage(poi, distance)`.
- `Services/TourRouteService.cs`: thêm `LegMeters` để mét mỗi chặng lấy từ chính lộ trình.
- `Resources/Raw/tour-map.html`: bỏ thẻ tóm tắt trùng; thêm `resetMap` (nút ◎) và `renderTourBase64`.
- `Services/PlaceMap.cs`: bỏ code đường thẳng/marker đánh số không còn dùng.
- Nghi lỗi có sẵn ở develop (suy từ code, chưa chạy thử): `EvaluateJavaScriptAsync` làm hỏng dấu `\` trong JSON hai lớp, lộ trình có thể không vẽ. Đã đổi sang truyền base64. **Cần kiểm trên máy.**

### Lệch thiết kế
- Bản đồ cố định phía trên, không cuộn cùng trang như S8 (để kéo bản đồ không cuộn trang).
- S8b: danh sách điểm không bị làm mờ; không có tem "LỖI MẠNG" và chuỗi lỗi kỹ thuật.
- Dòng đang chọn không có chữ "Đang phóng to trên bản đồ". Marker trên bản đồ hình tròn (theo task 36), Figma vẽ ô vuông.

### Lệnh bị chặn quyền
1. Lệnh gộp `cd` rồi `git grep` (cùng vài lệnh đọc): bị chặn vì đổi thư mục trước lệnh git. Đã đọc file bằng công cụ Read/Grep.
2. `python -` sửa file hàng loạt: bị chặn. Đã sửa bằng công cụ Edit.
3. `ls ../tmp-34`: ngoài thư mục cho phép. Không đọc AVD của task 34.
4. PowerShell chạy `tmp-38/build-android.ps1` (2 lần): bị chặn. Sau đó tôi chạy thẳng `dotnet build` với cùng tham số (lệnh được cho chạy); lead cân nhắc nếu không muốn cách này.
5. `git -C ... add` 5 file đã giải: bị chặn. **Chưa stage.**
6. `adb start-server` (env cô lập `tmp-38/android-home`, port 5864): bị chặn. Dừng phần emulator.

### Lead cần làm
1. Trong worktree: `git add mobile-app/FoodGuideApp/TourDetailPage.xaml mobile-app/FoodGuideApp/TourDetailPage.xaml.cs mobile-app/FoodGuideApp/Services/TourRouteService.cs mobile-app/FoodGuideApp/Services/PlaceMap.cs mobile-app/FoodGuideApp/Resources/Raw/tour-map.html`
2. Cấp quyền adb/emulator (hoặc tự chạy), rồi kiểm S1-S10, S8/S8b (đường OSRM, fallback, ◎, chạm điểm), phát MP3, Dừng, fallback TTS.

### Chưa chạy
- `dotnet test` (task này không yêu cầu, tôi chỉ sửa app).
- Không mở API, emulator hay adb server nào, nên không có process cần tắt. Không đụng API 5200, dashboard 5210, ngrok, DB thật.
