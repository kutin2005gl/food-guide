## Report: 13

- Summary: API từ chối latitude, longitude ngoài khoảng và bán kính âm; dashboard báo lỗi trước khi gửi. Thêm test CRUD POI. CI dùng `checkout@v5`, `setup-dotnet@v5`.
- Commands: `dotnet test tests/WebAPI.Tests` 39/39 pass; dashboard build 0 error (warning NU1510 có sẵn).
- Open issues: POI id 6 trong database thật vẫn có latitude 160, cần sửa trên dashboard (không tự sửa dữ liệu).
