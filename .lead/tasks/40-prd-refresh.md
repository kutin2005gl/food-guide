# 40 — PRD cũ + độ dài tour sai

Model: gpt-6.2-sol, effort medium.

## Goal
1. Độ dài tour Vĩnh Khánh ghi "~1.5 km" là sai (đo thật khoảng 740 m theo đường đi bộ): sửa trong docs/PRD.md, seeder và mọi chỗ khác nhắc tới (README, docs).
2. docs/PRD.md còn ghi app chưa phát MP3 và còn popup chọn QR Mạnh/Yếu. Thực tế hiện tại: app phát MP3 server `GET /api/Audio/{poiId}/{lang}`, lỗi thì dùng TTS máy (mobile-app/FoodGuideApp/Services/NarrationPlaybackService.cs); popup đã bỏ; có chạy nền Android/iOS (chưa kiểm trên iPhone thật); tour đi theo đường thật (TourRouteService.cs); bán kính Cài đặt có tác dụng (GeofenceSettings.cs). Đối chiếu code rồi mới sửa, không ghi điều không có trong code.

## Scope
Được sửa: docs/, README.md, WebAPI/Data/VinhKhanhSeeder.cs (chỉ chuỗi mô tả), test nếu assert chuỗi đó. Giữ văn phong tiếng Việt hiện có. Không đụng DB thật, không sửa code app, không commit.

## Acceptance
`dotnet build WebAPI/WebAPI.csproj --no-restore` và `dotnet test tests/WebAPI.Tests/WebAPI.Tests.csproj --no-restore` pass nếu có sửa seeder.

## Report
File đã sửa, từng chỗ đổi gì, việc còn mở.
