# Playwright cho WebAdmin

Dùng .NET SDK 10 và Node.js 20.3 trở lên. Chạy các lệnh sau từ thư mục gốc của worktree.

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
```

Runner dùng `dotnet run --no-launch-profile` để khởi động WebAPI (5841) và WebAdmin (5842) trên `127.0.0.1`. Proxy nội bộ dùng cổng 5843. Cần để trống cả ba cổng. Runner tạo SQLite riêng trong thư mục tạm của hệ điều hành, truyền mật khẩu quản trị ngẫu nhiên qua `SeedAdmin__Password`, rồi dừng tiến trình đã khởi động và dọn thư mục tạm khi kết thúc.

Hai dự án Chromium kiểm tra giao diện sáng ở **375 × 812** và **1280 × 800**. Các bài `@page` kiểm tra điều hướng, nội dung sau khi tải, tràn ngang của tài liệu, kích thước tối thiểu 44 × 44 CSS px của nút chính và điểm chạm điều hướng, cùng các rule axe có tag `wcag2a` hoặc `wcag2aa`. Các sai lệch được đính kèm trong `audit.json` và làm bài kiểm tra trang fail sau khi lưu ảnh và kết quả audit. Các bài `@flow` kiểm tra bàn phím ở trang đăng nhập, đăng xuất, POI, và luồng tạo rồi đổi thứ tự hai điểm dừng của Tour.

Proxy chuyển tiếp yêu cầu tới API thật. Bài kiểm tra trạng thái POI giữ yêu cầu danh sách để quan sát loading, trả danh sách rỗng và HTTP 503, sau đó chuyển lại API thật cho nút **Thử lại**. Nếu Tour trả đúng HTTP 500 khi tạo hoặc cập nhật, bài kiểm tra ghi chú PR #35, chụp thông báo lỗi và mở lại danh sách để kiểm tra dữ liệu đã lưu. Nếu Tour mới chưa xuất hiện thì bước cập nhật bị bỏ qua và có lý do trong báo cáo.

Yêu cầu tile OpenStreetMap nhận ảnh PNG thay thế. Leaflet và Bootstrap Icons sử dụng tệp từ các gói npm cùng phiên bản với trang thật. Bài kiểm tra bản đồ kiểm tra Leaflet và điểm đánh dấu mà không cần kết nối đến máy chủ tile hoặc CDN.

## Kết quả

Mỗi lần chạy ghi **video cho mọi test** qua chế độ `video: 'on'` của Playwright và chụp ảnh toàn trang cho từng trang ở từng viewport. [Tài liệu ghi video của Playwright](https://playwright.dev/docs/videos)

- `.lead/evidence/t1/test-results/` chứa video `.webm`, ảnh `.png` và kết quả axe theo test.
- `.lead/evidence/t1/playwright-report/index.html` chứa báo cáo HTML cùng các tệp đính kèm.
- `.lead/evidence/t1/results.json` chứa trạng thái test và các ghi chú về PR #35.

Playwright thay đầu ra trong thư mục bằng kết quả lần chạy mới. Audit tự động và bài kiểm tra bàn phím là một phần của kiểm tra WCAG AA. Các luồng dịch và phát âm thanh dùng dịch vụ ngoài không thuộc bộ test này.
