## Report: 26-a2-emulator-test

- **Kết quả:** Không đạt. App văng ở bước 1 trong cả bốn lần mở với lỗi `StaticResource not found for key Bg` tại `MainPage.xaml:6`. Các bước 2–6 bị chặn. [Logcat](D:/DoAnTMAT/feature_update/wt-codex-a2-emulator/.lead/evidence/a2/startup-crash.log)
- **Bằng chứng:** Video ghi tới màn hình splash. Chưa có ảnh bản đồ hoặc ảnh trạng thái thuyết minh. [Báo cáo chi tiết](D:/DoAnTMAT/feature_update/wt-codex-a2-emulator/.lead/reports/26-a2-emulator-test.md) · [Video](D:/DoAnTMAT/feature_update/wt-codex-a2-emulator/.lead/evidence/a2/TONG-HOP.mp4)
- **Kiểm tra:** WebAPI và APK Android build thành công. Cả 71 test API đều đạt. Đã dừng API, ADB và emulator của tác vụ.
- **Bàn giao:** Thay đổi chỉ gồm báo cáo và bằng chứng. Báo cáo chưa được commit vì môi trường từ chối quyền tạo Git `index.lock`.