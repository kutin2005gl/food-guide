# 23: Fix bug Tour: response lỗi vòng tham chiếu (Codex)

- **Goal:** `POST /api/Tour` và `PUT /api/Tour/{id}` lưu được dữ liệu nhưng trả về entity `Tour` (có navigation `TourPois` -> `Poi` -> ...) nên System.Text.Json ném lỗi vòng tham chiếu (cycle) -> client nhận 500 dù đã lưu.
- **Context:** `WebAPI/Controllers/TourController.cs`, `WebAPI/Models/Entities/Tour*.cs`, `Shared/` DTO, `tests/WebAPI.Tests/TourTests.cs`, `WebAdmin` nơi gọi API Tour (chỉ đọc để biết client đọc gì từ response), `AGENTS.md`.
- **Scope:** `WebAPI/Controllers/TourController.cs`, DTO phản hồi mới (trong `WebAPI/` hoặc `Shared/` nếu WebAdmin cần), `tests/WebAPI.Tests/**`. KHÔNG bật `ReferenceHandler.IgnoreCycles/Preserve` toàn cục; KHÔNG đổi schema DB/migration; không đổi route.
- **Việc:**
  1. Create/Update trả về DTO phẳng (Id, Name, Description, IsActive, Pois: [{Order, PoiId, Name}]) cùng hình dạng với GetAll; không trả entity EF ra ngoài. Kiểm tra các action khác của TourController cũng không trả entity có navigation.
  2. Kiểm tra WebAdmin còn đọc đúng response (nếu WebAdmin parse response của POST/PUT thì đảm bảo tương thích; nếu cần sửa WebAdmin thì sửa tối thiểu và ghi rõ).
  3. Test tích hợp success-path: tạo tour có >=2 POI -> 200/201 + body đúng thứ tự POI; sửa tour đổi thứ tự -> 200 + body mới; GET sau đó khớp. Test phải fail trên code cũ (ghi xác nhận trong report).
  4. Validate tối thiểu nếu chưa có: tên rỗng hoặc PoiId không tồn tại -> 400 (kèm test).
- **Acceptance:** `dotnet build` 0 warning mới; `dotnet test tests/WebAPI.Tests` pass toàn bộ.
- **Report:** `.lead/reports/23-tour-cycle-fix.md`: file đổi, test thêm, lệnh + kết quả, xác nhận test fail trước khi fix.
