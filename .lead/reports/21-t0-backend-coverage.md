## Report: 21-t0-backend-coverage

### Các endpoint còn thiếu ca kiểm thử chức năng

| Controller | Khoảng trống trước thay đổi | Ca kiểm thử bổ sung |
| --- | --- | --- |
| Tour | Nội dung `GET /api/tour` và hành vi của các thao tác ghi | Thứ tự điểm dừng, xóa mềm, dữ liệu sai trả 400, ID không tồn tại trả 404 |
| Analytics | Nội dung của tám báo cáo `GET` và dữ liệu hợp lệ, không hợp lệ gửi qua `POST /api/analytics/event` | Chuẩn hóa sự kiện khách, tổng hợp lượt nghe, thời lượng trung bình, xu hướng, lịch sử, loại phiên cũ, heatmap, tuyến đường và từ chối sự kiện lỗi |
| Language | `POST /api/language` và `DELETE /api/language/{id}` | Thêm, đọc công khai và xóa ngôn ngữ, kiểu dữ liệu sai trả 400, xóa lại trả 404 |
| Auth | Nội dung `GET /api/auth/users` và các nhánh của `PUT /api/auth/users/{id}/toggle` | Kiểm tra dữ liệu người dùng, khóa rồi mở khóa, ID sai kiểu trả 400, ID không tồn tại trả 404 |
| QR và PublicPoi | Nội dung kết quả QR và trường hợp POI không tồn tại | URL theo cấu hình, chữ ký PNG, hai loại QR khác nhau, cả ba đường dẫn QR và trang đích trả 404 khi thiếu POI |
| Monitoring | `GET /api/monitoring/weekly` | Bảy ngày UTC từ thứ Hai, gộp hai nguồn sự kiện và đếm thiết bị duy nhất |
| Usage | Nội dung `GET /api/usage/summary` và lỗi ở `POST /api/usage/events` | Tổng hợp sự kiện theo phiên khách, giới hạn khoảng ngày, từ chối loại sự kiện rỗng |
| Translation | Lưu bản nguồn, nội dung thống kê và xóa ID không tồn tại | Lưu và đọc bản nguồn, kiểm tra mẫu số thống kê, xóa và trả 404 khi xóa lại |
| POI | Upload ảnh thành công | Ảnh có URL trong chi tiết POI và được phục vụ nguyên vẹn từ web root tạm |

`AuthorizationTests.AdminEndpointsRejectAnonymousAndStaff` đã kiểm tra 401 cho khách và 403 cho Staff trên tất cả route chỉ dành cho Admin trong bảng. Các ca mới tái sử dụng `ApiFactory` với SQLite in-memory riêng cho từng ca. Ca Translation giới hạn ngôn ngữ trong DB thử nghiệm để không gọi dịch vụ mạng.

### Kết quả coverage

| Chỉ số | Trước | Sau |
| --- | ---: | ---: |
| Ca kiểm thử đạt | 48 | 68 |
| Line coverage của WebAPI | 86,76% | 96,30% |

Thêm 20 ca kiểm thử. Line coverage của WebAPI tăng 9,54 điểm phần trăm, đo bằng Coverlet trên bản Release. Baseline chỉ bổ sung collector vào bộ test ban đầu. CI đọc báo cáo Cobertura và in tỷ lệ vào log và GitHub Actions job summary. CI không đặt ngưỡng coverage.

### Lệnh đã chạy

- `dotnet build` → thành công, 0 cảnh báo, 0 lỗi.
- `dotnet test tests/WebAPI.Tests` → 68 đạt, 0 lỗi, 0 bỏ qua.
- `dotnet test tests/WebAPI.Tests --configuration Release --collect:"XPlat Code Coverage"` trên baseline → 48 đạt, WebAPI 86,76%.
- `dotnet build FoodGuide.Tests.slnx --configuration Release` → thành công, 0 cảnh báo, 0 lỗi.
- `dotnet test FoodGuide.Tests.slnx --configuration Release --no-build --collect:"XPlat Code Coverage"` → 68 đạt, WebAPI 96,30%. Chạy bước đọc Cobertura tại máy cục bộ và xác nhận kết quả trong job summary giả lập. Workflow GitHub Actions chưa chạy trên runner.
- `dotnet build WebAdmin/WebAdmin.csproj --configuration Release` → thành công, 2 thông báo NU1510 cho cùng khai báo `Microsoft.Extensions.Http` hiện có, 0 lỗi.
- `git diff --check` → thành công.

Máy cục bộ chặn đọc cấu hình NuGet người dùng và gặp lỗi TLS khi restore trực tiếp. Lệnh kiểm tra dùng cấu hình NuGet tạm, bộ nhớ đệm gói sẵn có và gói Coverlet 6.0.4 lấy từ NuGet vào nguồn cục bộ. Các tệp phục vụ việc kiểm tra nằm trong thư mục TestResults được Git bỏ qua. [Gói coverlet.collector 6.0.4](https://www.nuget.org/packages/coverlet.collector/6.0.4)

### Lỗi phát hiện

- `POST /api/tour` với danh sách POI hợp lệ và `PUT /api/tour/{id}` với tour đang hoạt động đều lưu thay đổi trước khi phản hồi lỗi. Kiểm tra với `WebApplicationFactory` xác nhận `System.Text.Json.JsonException` khi tuần tự hóa vòng tham chiếu `TourPois.Tour`, rồi đọc lại bằng `GET /api/tour` xác nhận thứ tự POI mới đã lưu. Hai ca phản hồi thành công còn chờ sửa lỗi trong WebAPI.
