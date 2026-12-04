# 47 — Kiểm thử bảo mật toàn hệ thống (trước khi merge develop → main)

Model: gpt-6.2-sol, effort high (bảo mật, cần soát kỹ).

## Goal
Tìm lỗ hổng thật trong WebAPI, WebAdmin, trang công khai QR và app MAUI (phần gọi API), có bằng chứng; sửa các lỗi Critical/High kèm test; liệt kê phần còn lại.

## Môi trường (bắt buộc)
- Chỉ chạy API TẠM: port 5847, DB tạm trong `../tmp-47` (tạo mới bằng seed, KHÔNG copy DB thật), `AzureTts:Key=dummy`, `AzureTts:Region=dummy`, `Jwt:Key` giả ≥ 32 ký tự, `SeedAdmin:Password` giả. Nếu cần WebAdmin thì port 5848 trỏ API 5847.
- KHÔNG đụng API 5200, dashboard 5210, ngrok, `WebAPI/FoodGuide.db`, user-secrets. KHÔNG gọi Azure thật, không gửi request ra ngoài trừ NuGet/npm audit. Không cài công cụ hệ thống. Chỉ tắt process do mình mở; xong thì tắt hết.
- NuGet đã restore sẵn: dùng `--no-restore`.
- Cùng một lỗi sau 2 lần thử thì dừng, viết mục "Cần hỗ trợ".

## Checklist (mỗi mục: PASS / FINDING kèm bằng chứng request/response hoặc file:dòng)
1. AuthN: JWT (ký, hạn, issuer/audience, thuật toán, key yếu/fallback khi thiếu `Jwt:Key` ngoài Development), đăng nhập (brute force, lộ thông tin user tồn tại, hash BCrypt), đổi mật khẩu.
2. AuthZ: thử TỪNG endpoint ghi/đọc nhạy cảm với: không token, token Staff gán POI A thao tác POI B (IDOR), Staff gọi API chỉ dành Admin (tour, ngôn ngữ, tài khoản, analytics, monitoring), token hết hạn/sửa chữ ký. Lập bảng endpoint × role.
3. Input: upload ảnh (loại file, kích thước, đuôi giả, path traversal tên file, SVG có script), validation DTO, số âm/ngoài khoảng (toạ độ, bán kính), chuỗi rất dài.
4. Injection/XSS: SQL (EF raw query nếu có), XSS ở trang `/p/{poiId}` và dashboard (tên/mô tả/thuyết minh chứa `<script>`), header injection.
5. Lạm dụng chi phí/tài nguyên: endpoint TTS/Audio có thể bị gọi nặc danh để đốt tiền Azure? (dùng key giả, chỉ xác định đường đi code + có cache/giới hạn không); analytics/usage nặc danh ghi DB không giới hạn; rate limiting.
6. Cấu hình: CORS, HTTPS/HSTS, security headers, Swagger lộ ở Production, thông báo lỗi lộ stack trace, `AllowedHosts`, cookie.
7. Secret: quét toàn bộ lịch sử git (`git log -p --all`) và file hiện tại tìm key/mật khẩu/token/chuỗi kết nối (Azure, JWT, ngrok authtoken...). Ghi đường dẫn/commit, KHÔNG in giá trị secret ra report (che bớt).
8. Thư viện: `dotnet list <csproj> package --vulnerable --include-transitive` cho WebAPI, WebAdmin, Shared, app; `npm audit` trong tests/e2e.
9. App MAUI: secret nhúng trong app, HTTP cleartext, deep link `foodguide://poi/{id}` với id bất thường, dữ liệu lưu cục bộ.

## Sửa
- Critical/High: sửa trong worktree này + test xUnit trong `tests/WebAPI.Tests` chứng minh đã chặn. Không đổi schema DB nếu tránh được; nếu bắt buộc thì DỪNG và ghi vào report để lead quyết.
- Medium/Low: không sửa, chỉ ghi đề xuất.
- Không commit (lead commit).

## Acceptance
`dotnet build WebAPI/WebAPI.csproj --no-restore` và `dotnet test FoodGuide.Tests.slnx --no-restore` xanh (ghi số test trước/sau).

## Report (`.lead/reports/47-security-audit.md`)
Bảng tóm tắt findings (ID, mức độ, khu vực, trạng thái đã sửa/chưa), chi tiết từng finding (mô tả, cách tái hiện, bằng chứng, cách sửa), bảng endpoint × role, kết quả quét secret và thư viện, lệnh đã chạy + kết quả, mục "Cần hỗ trợ" nếu có.
