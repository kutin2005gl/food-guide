# 41 — App: cache offline cho Tour, danh sách POI mở chậm

Model: gpt-6.2-sol, effort high.

## Goal
1. Trang Tour/chi tiết tour không có cache offline: cache danh sách tour + chi tiết (giống cách PoiCacheService làm cho POI); mất mạng thì hiện dữ liệu cache.
2. Tab danh sách POI mất > 8 s mới hiện: tìm nguyên nhân trong code (vd chờ mạng trước khi hiện cache, tải tuần tự, geolocation chặn UI) rồi hiện cache ngay, làm mới sau.
Không đổi giao diện ngoài trạng thái tải cần thiết; chữ UI tiếng Việt (qua UiText/LocalizationHelper như hiện có).

## Scope
Được sửa: mobile-app/ (và test project của app nếu có). Không sửa WebAPI/WebAdmin, không đổi package nếu không bắt buộc, không đụng DB, API 5200, dashboard 5210, ngrok. Không dừng process không do mình mở. Không commit.

## Acceptance
Build Android pass với .NET SDK 9.0.319 (SDK 10 lỗi NETSDK1147; Android SDK/JDK ở D:/Android), không warning mới. Nếu sandbox không build được thì ghi rõ lệnh + lỗi (CI sẽ compile). Logic thuần có test nếu repo đã có chỗ đặt test cho app. Cùng một lỗi sau 2 lần thử thì dừng, viết "Cần hỗ trợ".

## Report
Nguyên nhân chậm (file:line), file đã sửa, lệnh + kết quả, việc chưa kiểm được.

## Môi trường (lead)
Đã có `global.json` tạm (SDK 9.0.319) ở gốc worktree: không commit, không xoá. Package đã restore: build bằng `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android --no-restore -p:AndroidSdkDirectory=D:/Android/sdk` (JDK trong D:/Android).
