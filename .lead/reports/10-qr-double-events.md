## Report: 10

- Summary: mỗi lần quét QR app ghi `qr_scan` và thêm 2 event `qr_monitoring_increment`. Đã bỏ 2 event thừa; Monitoring không đếm event cũ loại đó nữa (dữ liệu cũ không bị xoá).
- Files changed: `QrScannerPage.xaml.cs`, `UsageTrackingService.cs`, `MonitoringController.cs`, `tests/WebAPI.Tests/MonitoringTests.cs`.
- Commands: `dotnet test tests/WebAPI.Tests` 34/34 pass; MAUI Windows build 0 error.
- Open issues: chưa quét QR thật trên thiết bị.
