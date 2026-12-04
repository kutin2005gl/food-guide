# Task 38: app MP3 Azure + sửa lỗi + dựng UI theo Figma

Bạn là WORKER (bỏ qua vai lead trong CLAUDE.md). Worktree này tách từ `codex/app-behavior` (PR #48, task 34). Chỉ sửa `mobile-app/FoodGuideApp/**` và `.lead/`. Không sửa WebAPI/WebAdmin/Shared. Không commit (sandbox chặn); lead commit.

Làm LẦN LƯỢT. Xong mỗi phần: build Android đạt 0 lỗi, rồi lưu `git add -N . ; git diff > ../tmp-38/phanN.patch` (nếu `add -N` bị chặn thì chỉ cần `git diff` + chép file mới) và cập nhật report, để dừng giữa chừng vẫn dùng được.

## Phần 1: phát MP3 từ server
- `GET /api/Audio/{poiId}/{lang}` (đã có sẵn, trả audio/mpeg). Cả đường tự phát theo geofence (`AudioQueueManager`) và nút nghe tay.
- Lỗi / timeout (vài giây) / offline -> TTS máy như hiện tại.
- Giữ: Dừng, audio focus, chạy nền iOS/Android, analytics thời lượng nghe thật.
- Thư viện miễn phí được phép (vd Plugin.Maui.Audio); phải compile được cho iOS (CI publish-ios) và net9.0.

## Phần 2: lỗi còn lại
- Tâm bản đồ mặc định Đà Nẵng -> phố Vĩnh Khánh, Q4.
- Xoá `PoiDetailPage` (không có đường vào) và `Models/TourPoiDisplayItem.cs` nếu thật sự không dùng.
- ANR khi mở nguội / nhập bán kính lần đầu: giảm việc trên UI thread nếu tìm được nguyên nhân.

## Phần 3: dựng UI theo Figma
- Ảnh thiết kế: `D:/DoAnTMAT/figma-export/*.png` (component sheet, S1-S10, S5b, S8b). Mở xem từng ảnh. Đối chiếu `DESIGN.md`. Chỉ light, màu chính #00704a, viền đậm, nhãn kiểu tem.
- Thứ tự: 3a tokens/style/component + tab bar; 3b S3, S4, S5, S5b, S6; 3c S1, S2, S7, S8, S8b, S9, S10.
- Text tiếng Việt, giữ cơ chế đa ngôn ngữ (`LanguageManager`). Giữ mọi chức năng đang có.
- Không bịa dữ liệu: phần thiết kế cần dữ liệu/chức năng app/API chưa có thì ẩn và ghi vào report.
- Thanh tiến độ S4 dùng thời lượng MP3; khi fallback TTS thì ẩn.

## Kiểm tra
- Build: .NET SDK 9.0.319, net9.0-android, Android SDK/JDK ở D:/Android (xem `.lead/reports/34-app-behavior.md`; SDK 10 lỗi NETSDK1147).
- `dotnet test tests/WebAPI.Tests` đạt. Không warning mới đáng kể.
- Emulator: dùng được AVD như task 34; API tạm port 58xx + DB bản sao trong `../tmp-38`. KHÔNG đụng API 5200, dashboard 5210, ngrok, DB thật. Tắt process mình mở khi xong.
- Evidence: `.lead/evidence/38/` gồm ảnh mỗi màn (đặt tên theo S1..S10) và 1 video tổng hợp `TONG-HOP.mp4`.
- Cùng một lỗi sau 2 lần thử thì dừng, ghi mục "Cần hỗ trợ" rồi làm phần tiếp theo nếu không phụ thuộc.

## Report
Cuối cùng trả: tệp thay đổi theo từng phần, lệnh + kết quả, chỗ lệch thiết kế, việc chưa kiểm.
