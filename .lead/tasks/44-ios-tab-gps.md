# 44 — iOS: icon tab quá to + bật GPS lâu có vị trí

## Goal
1. iPhone: 4 icon ở tab bar được vẽ cỡ 96x96, đè lên nhãn. Resources/Images/*_tab.svg được khai báo bằng wildcard MauiImage không có BaseSize. Đặt cỡ hiển thị chuẩn (khoảng 24x24) cho 4 icon tab, không đổi cỡ ảnh khác. Kiểm AppShell.xaml.cs vẫn trỏ đúng tên.
2. iPhone: bật công tắc GPS thì lâu mới có vị trí. Nguyên nhân nghi ngờ (kiểm lại bằng code): vòng tracking trong MainPage.xaml.cs đọc foregroundTrackingService.LatestLocation, lúc mới Start thì null → chờ trackingRetryInterval (8 s). Sửa để có vị trí đầu tiên càng sớm càng tốt: ví dụ khi service đang chạy mà chưa có toạ độ thì thử lại sau ~1 s (có giới hạn, sau đó mới giãn ra), và/hoặc IosLocationTrackingService dùng ngay manager.Location đã có nếu còn mới (<= 2 phút) và chính xác hợp lệ. Kiểm cả AndroidLocationTrackingService có cùng vấn đề không. Không đổi hành vi geofence, analytics, chạy nền, thông báo "GPS chưa ổn định" (vẫn chỉ hiện sau khoảng thời gian tương đương hiện tại, không hiện sớm hơn).

## Files allowed
mobile-app/FoodGuideApp/** (chỉ phần cần thiết).
## Out of scope
Backend, WebAdmin, README, đổi thiết kế khác.
## Acceptance
`dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android --no-restore -p:AndroidSdkDirectory=D:/Android/sdk` : 0 error, không thêm warning (baseline 11). iOS do CI compile.
Không commit. Cùng một lỗi sau 2 lần thử thì dừng, ghi "Cần hỗ trợ".
## Report
Summary, files changed, commands + results, open issues.
