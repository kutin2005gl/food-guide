# Task 38c: giải conflict + kiểm app trên emulator

Bạn là WORKER (bỏ qua vai lead trong CLAUDE.md). Trả lời ngắn, tiết kiệm token.

1. Worktree đang merge dở `foodguide/develop` vào `codex/app-figma`. Giải conflict `mobile-app/FoodGuideApp/TourDetailPage.xaml(.cs)`: GIỮ logic lộ trình thật của develop (TourRouteService, tour-map.html: đường đi OSRM, fallback đường thẳng) và giao diện Figma của task 38 (S8, S8b trong `D:/DoAnTMAT/figma-export/`). Bỏ code đường thẳng/ước lượng thừa của task 38. `git add` các file đã giải, KHÔNG commit.
2. Build Android (SDK .NET 9.0.319, xem `.lead/reports/34-app-behavior.md`) đạt 0 lỗi.
3. Chạy emulator (AVD `foodguide_api35`, SDK `D:/Android`; cách task 34 làm xem `.lead/evidence` và report). API tạm port 58xx + DB bản sao trong `../tmp-38`. KHÔNG đụng API 5200, dashboard 5210, ngrok, DB thật. KHÔNG tắt process bạn không mở. Máy ít RAM: nếu không boot được sau 2 lần thì dừng và ghi lại.
4. Kiểm S1-S10 so với ảnh Figma, phát MP3, Dừng, fallback TTS; sửa lỗi nặng (chỉ `mobile-app/FoodGuideApp/**`).
5. Evidence `.lead/evidence/38/`: ảnh từng màn + 1 video `TONG-HOP.mp4`.
6. Report ngắn `.lead/reports/38c-merge-verify.md`: đạt/lệch, đã sửa, chưa kiểm. Tắt process bạn mở.
