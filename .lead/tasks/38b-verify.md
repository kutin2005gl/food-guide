# Task 38b: kiểm app task 38 trên emulator

Bạn là WORKER (bỏ qua vai lead trong CLAUDE.md). Đọc `.lead/tasks/38-app-mp3-figma.md`, `.lead/reports/38-app-mp3-figma.md`, `.lead/reports/34-app-behavior.md`.

- ADB lần trước bị chặn khi tạo `.android`: đặt `ANDROID_USER_HOME`, `ANDROID_SDK_HOME`, `HOME`/`USERPROFILE` (cho process adb/emulator) vào `../tmp-38/android-home`, adb server port riêng. Task 34 đã chạy được AVD cô lập ở `../tmp-34/isolated-avd`.
- API tạm port 58xx + DB bản sao trong `../tmp-38`. Muốn thử MP3 thật: API đọc `AzureTts:Key` từ user-secrets; nếu sandbox không đọc được thì đặt một file .mp3 vào thư mục cache audio của API tạm (xem `AudioCacheService`). KHÔNG in/chép key. KHÔNG đụng API 5200, dashboard 5210, ngrok, DB thật.
- Kiểm: mọi màn S1-S10 so với `D:/DoAnTMAT/figma-export/*.png`; phát MP3, Dừng, fallback TTS khi API tắt; không crash/ANR. Sửa lỗi tìm thấy (chỉ trong `mobile-app/FoodGuideApp/**`), không commit.
- Evidence `.lead/evidence/38/`: ảnh từng màn (S1..S10) + 1 video `TONG-HOP.mp4`.
- Cùng một lỗi sau 2 lần thử thì dừng, ghi "Cần hỗ trợ". Report: màn nào đạt/lệch, lỗi đã sửa, chưa kiểm. Tắt process mình mở.
