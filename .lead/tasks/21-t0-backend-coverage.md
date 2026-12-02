# T0: tăng độ phủ test backend + coverage trong CI (Codex)

- **Goal:** test tích hợp cho endpoint chưa có test; CI in báo cáo coverage.
- **Context:** `tests/WebAPI.Tests/`, `WebAPI/Controllers/`, `.github/workflows/`, `AGENTS.md`. Hiện 48 test pass.
- **Scope:** `tests/WebAPI.Tests/**`, `.github/workflows/*.yml`. KHÔNG đổi code WebAPI (nếu phát hiện bug thì ghi vào report, không sửa).
- **Việc:**
  1. Liệt kê controller/endpoint chưa có test (Tour, Analytics, Languages, Users, QR, Monitoring...), viết test tích hợp (WebApplicationFactory, DB tạm) cho: happy path, 401/403 khi thiếu quyền, 400 khi dữ liệu sai, 404.
  2. Thêm coverlet (collector) trong CI: chạy `dotnet test --collect:"XPlat Code Coverage"` và in tóm tắt (line coverage %) vào log hoặc job summary; không đặt ngưỡng chặn.
  3. Test phải ổn định (không phụ thuộc thứ tự, port, giờ).
- **Acceptance:** `dotnet build` 0 warning mới; `dotnet test tests/WebAPI.Tests` pass.
- **Report:** `.lead/reports/21-t0-backend-coverage.md`: số test thêm, coverage trước/sau, bug phát hiện (nếu có), lệnh + kết quả.
