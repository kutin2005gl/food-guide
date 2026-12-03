# 26 (A2): test app MAUI trên emulator + quay màn hình (Codex)

- **Goal:** kiểm chứng màn chính mới (A1, PR #36): bản đồ trên, thẻ POI gần nhất, tem "ĐANG THUYẾT MINH" + nút "Dừng" khi tự phát TTS trong bán kính POI, LIVE ẩn khi dừng theo dõi. Quay video bằng chứng.
- **Context:** `.lead/reports/05-android-env.md` (lệnh SDK/emulator), `.lead/reports/09-android-api-test.md` (cách test trước: `-p:ApiBaseUrl=http://10.0.2.2:<port>`, `adb install --no-incremental`, `adb emu geo fix`), `.lead/reports/24-a1-maui-redesign.md` (control: `liveBadge`, `ttsBannerBorder`, `ttsStampLabel`, `ttsPoiNameLabel`, `stopTtsButton`), `tools/update-real-db` + `WebAPI/Data/VinhKhanhContent.cs` (toạ độ 7 quán Vĩnh Khánh).
- **Scope:** CHỈ tạo file trong `.lead/evidence/a2/` (ignored) và report. KHÔNG sửa code app/API; bug ghi vào report.
- **Môi trường:** API tạm cổng 58xx với DB SQLite tạm (bản sao seed mới, KHÔNG dùng `WebAPI/FoodGuide.db` thật), build app trỏ `http://10.0.2.2:<port>`. AVD `foodguide_api35` headless (`-no-window -gpu swiftshader_indirect`; thử có audio nếu được, không thì `-no-audio`). RAM máy 7.8 GB: tắt mọi process mình tạo khi xong (emulator, API). Không tắt process không phải của mình.
- **Video (owner yêu cầu):** chỉ nộp **1 video tổng hợp** `.lead/evidence/a2/TONG-HOP.mp4` quay liền mạch bước 1-6 theo thứ tự (`adb shell screenrecord`, giới hạn 180s/lần: nếu cần nhiều phần thì nối thành 1 file, vd. bằng ffmpeg tải tạm vào thư mục ngoài repo; nếu không nối được thì đánh số `TONG-HOP-1.mp4`, `TONG-HOP-2.mp4`). Không quay video riêng từng bước. Bằng chứng từng bước dùng screenshot + `uiautomator dump` + logcat.
- **Kịch bản:**
  1. Mở app: bản đồ ở trên (>=55% chiều cao), có marker; thẻ POI gần nhất bên dưới.
  2. Bắt đầu theo dõi -> LIVE hiện. `adb emu geo fix` ra ngoài bán kính, rồi vào trong bán kính một quán Vĩnh Khánh -> tem ĐANG THUYẾT MINH + tên quán + nút Dừng hiện (xác nhận bằng uiautomator dump và logcat `[AUDIO] Playing`).
  3. Bấm Dừng -> tem ẩn, logcat có audio bị huỷ.
  4. Vào POI khác, để TTS phát hết (hoặc lỗi -7) -> tem tự ẩn.
  5. Dừng theo dõi -> LIVE và tem ẩn.
  6. Kiểm tra nhanh các trang khác không vỡ (danh sách POI, Tour, Cài đặt) với theme sáng mới.
- **Acceptance:** report có bảng Đạt/Không đạt theo từng bước kèm bằng chứng (đường dẫn video/ảnh/dump/log trong `.lead/evidence/a2/`).
- **Report:** `.lead/reports/26-a2-emulator-test.md`: lệnh đã chạy, bảng kết quả, bug tìm được, phần không test được (âm thanh thật, thiết bị thật, TTS lỗi -7, tile OSM).
- **Worker:** Codex `gpt-6.2-sol`, effort **high** (lý do: emulator + API tạm + geo fix nhiều bước, dễ lỗi môi trường).
- **Ảnh cho README (thêm):** chụp 2 ảnh PNG dọc, rõ, theme sáng: `.lead/evidence/a2/app-map.png` (bước 1: bản đồ trên + thẻ POI) và `.lead/evidence/a2/app-narrating.png` (bước 2: tem ĐANG THUYẾT MINH + nút Dừng). Lead sẽ chép vào README.
