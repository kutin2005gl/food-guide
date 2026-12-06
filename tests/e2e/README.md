# Playwright cho WebAdmin

Dùng .NET SDK 10 và Node.js 22.13 trở lên (bài `review.spec.ts` dùng `node:sqlite` để thêm địa điểm chờ duyệt vào SQLite tạm của runner; runner truyền đường dẫn qua `E2E_DB`). Chạy các lệnh sau từ thư mục gốc của worktree.

```sh
cd tests/e2e
npm ci
npx playwright install chromium
npm test
```

Có thể lọc theo màn hình hoặc loại kiểm tra.

```sh
npm test -- --project=phone
npm test -- --grep @flow
npm test -- --grep @page
npm test -- --grep @demo
npm test -- --grep @readme
```

`@readme` chụp lại 12 ảnh trong `docs/images/screenshots/admin-*.png` (10 trang bản laptop, 2 trang thêm bản phone). Chạy riêng, không chạy cùng bài khác, vì bài chỉ chụp khi database còn đúng dữ liệu mẫu (8 POI: khu Vĩnh Khánh và 7 quán); nếu không bài tự bỏ qua. Ảnh chụp trang Giám sát nên chạy với `AzureTts__Key=` (rỗng) để trang hiện cảnh báo "Chưa bật" thay vì lỗi HTTP 401 do khóa giả.

Runner dùng `dotnet run --no-launch-profile` để khởi động WebAPI (5841) và WebAdmin (5842) trên `127.0.0.1`. Proxy nội bộ dùng cổng 5843. Cần để trống cả ba cổng. Runner tạo SQLite riêng trong thư mục tạm của hệ điều hành, truyền mật khẩu quản trị ngẫu nhiên qua `SeedAdmin__Password`, rồi dừng tiến trình đã khởi động và dọn thư mục tạm khi kết thúc.

Hai dự án Chromium kiểm tra giao diện sáng ở **375 × 812** và **1280 × 800**. Các bài `@page` kiểm tra điều hướng, nội dung sau khi tải, tràn ngang của tài liệu, kích thước tối thiểu 44 × 44 CSS px của nút chính và điểm chạm điều hướng, cùng các rule axe có tag `wcag2a` hoặc `wcag2aa`. Các sai lệch được đính kèm trong `audit.json` và làm bài kiểm tra trang fail sau khi lưu ảnh và kết quả audit. Các bài `@flow` kiểm tra bàn phím ở trang đăng nhập, đăng xuất, POI, và luồng tạo Tour ba điểm dừng cùng một tỉnh rồi đổi thứ tự, luật "một tour chỉ gồm điểm của một tỉnh" (API trả 400, giao diện không cho thêm điểm tỉnh khác) và luồng chọn mã QR rồi xem bản in.

Proxy chuyển tiếp yêu cầu tới API thật. Bài kiểm tra trạng thái POI giữ yêu cầu danh sách để quan sát loading, trả danh sách rỗng và HTTP 503, sau đó chuyển lại API thật cho nút **Thử lại**. Khi tạo và cập nhật Tour, test kiểm tra HTTP 200 và đối chiếu thứ tự, ID và tên của ba POI trong DTO trả về.

Yêu cầu tile OpenStreetMap nhận ảnh PNG thay thế. Leaflet và Bootstrap Icons sử dụng tệp từ các gói npm cùng phiên bản với trang thật. Bài kiểm tra bản đồ kiểm tra Leaflet và điểm đánh dấu mà không cần kết nối đến máy chủ tile hoặc CDN.

## Kết quả

Bài `@demo` chạy một lượt ở viewport 1280 × 800, dừng khoảng một giây ở từng trang, và xuất video tổng hợp. Các bài còn lại chỉ giữ video khi thất bại. Các bài `@page` chụp ảnh toàn trang cho từng viewport.

- `.lead/evidence/t1/TONG-HOP.webm` là video từ đăng nhập qua các trang chính đến đăng xuất.
- `.lead/evidence/t1/test-results/` chứa video `.webm`, ảnh `.png` và kết quả axe theo test.
- `.lead/evidence/t1/playwright-report/index.html` chứa báo cáo HTML cùng các tệp đính kèm.
- `.lead/evidence/t1/results.json` chứa trạng thái test và ghi chú nếu bản đồ POI cần bấm **Căn giữa**.

Playwright thay đầu ra trong thư mục bằng kết quả lần chạy mới. Audit tự động và bài kiểm tra bàn phím là một phần của kiểm tra WCAG AA. Các luồng dịch và phát âm thanh dùng dịch vụ ngoài không thuộc bộ test này.
