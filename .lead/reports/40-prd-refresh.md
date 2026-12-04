## Report: 40-prd-refresh

Đã sửa độ dài tour đi bộ Vĩnh Khánh thành **khoảng 740 m** và đối chiếu PRD với mã nguồn hiện tại. Các thay đổi chưa được commit theo yêu cầu của brief.

**File đã sửa**

- [docs/PRD.md](D:/DoAnTMAT/feature_update/wt-codex-prd/docs/PRD.md) — Cập nhật độ dài tour, luồng phát MP3 với TTS dự phòng, quét QR mở thẳng chi tiết quán, theo dõi nền Android/iOS, lộ trình đi bộ qua OSRM và bán kính tuỳ chỉnh 10–200 m. Cập nhật checklist thực địa tương ứng.
- [docs/diagrams.md](D:/DoAnTMAT/feature_update/wt-codex-prd/docs/diagrams.md) — Đồng bộ sơ đồ kiến trúc và các luồng geofence, phát thuyết minh, quét QR.
- [README.md](D:/DoAnTMAT/feature_update/wt-codex-prd/README.md) — Bổ sung độ dài khoảng 740 m vào mô tả tour mẫu.
- [WebAPI/Data/VinhKhanhSeeder.cs](D:/DoAnTMAT/feature_update/wt-codex-prd/WebAPI/Data/VinhKhanhSeeder.cs:9) — Chỉ sửa chuỗi mô tả tour.

**Kiểm tra**

- `dotnet build WebAPI/WebAPI.csproj --no-restore` — đạt, 0 cảnh báo và 0 lỗi.
- `dotnet test tests/WebAPI.Tests/WebAPI.Tests.csproj --no-restore` — 72/72 test đạt khi chạy lại. Lần đầu compiler bị từ chối ghi DLL của `UpdateRealDb`.
- `git diff --check` — đạt.

**Việc còn mở**

- Cần kiểm tra GPS và thuyết minh khi khoá màn hình trên iPhone thật.
- DB hiện có có thể vẫn lưu mô tả cũ. Đợt này chỉ cập nhật chuỗi trong seeder.