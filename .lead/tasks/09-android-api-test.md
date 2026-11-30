# Task 09: test app Android với API mới

- **Agent:** Lead.
- **Goal:** xác nhận app Android vẫn chạy đúng sau khi API có JWT và phân quyền (task 07).
- **Context:** `.lead/reports/05-android-env.md`.
- **Scope:** chỉ `.lead/`. Không sửa code app.
- **Môi trường:** API tạm cổng 5821, database là bản sao, APK build với `-p:ApiBaseUrl=http://10.0.2.2:5821`.
- **Test:** POI, chi tiết POI, Tour, Cài đặt, GPS giả lập; ghi rõ phần chưa test được.
