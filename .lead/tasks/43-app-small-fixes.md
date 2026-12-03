# 43 — Lỗi nhỏ app còn lại (backlog)

Model: gpt-6.2-sol, effort high.

## Goal
1. Bản đồ chi tiết tour: nếu khởi tạo lúc offline (nền trắng), bật mạng rồi "Thử lại" phải tải lại nền (vd redraw tile layer trong tour-map.html khi render lại). Xem .lead/reports/41d-emulator.md lỗi 1.
2. Lộ trình ước lượng không được ghi nguồn "OSRM" ở góc bản đồ (41d mục 4).
3. Tab Bản đồ khi offline và không có Leaflet: hiện thông báo + Thử lại thay vì trống (41d mục 3), theo cách TourDetailPage đã làm; đủ 6 ngôn ngữ.
4. Analytics không retry: sự kiện gửi lỗi được giữ trong hàng chờ nhỏ có giới hạn (lưu file), gửi lại ở lần sau; không gửi trùng khi đã thành công; không chặn UI. Đọc AnalyticsService/UsageTrackingService và API nhận trước khi làm.

## Scope
Chỉ mobile-app/. Giữ contract API. Không commit, không đụng DB thật, API 5200, 5210, ngrok.

## Acceptance
Build Android (lệnh dưới) 0 lỗi, không warning mới. Cùng một lỗi sau 2 lần thử thì dừng, viết "Cần hỗ trợ".

## Môi trường
Đã có `global.json` tạm (SDK 9.0.319): không commit, không xoá. Package đã restore: `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android --no-restore -p:AndroidSdkDirectory=D:/Android/sdk` (JDK trong D:/Android; keystore debug tạm có thể để trong ../tmp-43).

## Report
File đã sửa, lệnh + kết quả, việc chưa kiểm.

## Vòng 2 (lead review)
Sự kiện `location` KHÔNG được lưu hàng chờ / gửi bù (server đóng dấu giờ lúc nhận → sai thời điểm, và chiếm hết 64 chỗ): gửi 1 lần, lỗi thì bỏ, như trước. Các sự kiện khác giữ như hiện tại. Sửa gọn nhất có thể, build lại.
