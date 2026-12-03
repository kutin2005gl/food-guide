## Report: 38d-emulator (model: claude-sonnet-5-5)

Chạy trên `foodguide_api35` (`-read-only -no-window -no-snapshot -memory 2048`), API tạm `localhost:5860` + DB bản sao `tmp-38/api/verify-38b`. APK: bản build 02:09 của task 38c. Không commit.

### Đạt
| Mục | Kết quả |
|---|---|
| Tour: đường vẽ | Đạt với đường thẳng fallback (7 marker đánh số, tem "LỘ TRÌNH ƯỚC LƯỢNG", thẻ lỗi + Thử lại). Đường OSRM thật **chưa thấy** |
| Tour: nút ◎ | Đạt: kéo bản đồ đi rồi bấm, về đủ 7 điểm |
| Tour: chạm dòng điểm dừng | Đạt: zoom, popup, marker cam, tô dòng, nút "Chi tiết" mở đúng quán |
| Bản đồ (S3) | Đạt: tile OSM, 7 quán, vòng bán kính, thẻ "Quán gần nhất". GPS đang tắt, chưa thử bật |
| TTS fallback | Đạt: API trả 503, Google TTS tổng hợp giọng vi-VN, `AudioTrack` ở `started` |
| Dừng | Đạt với TTS: nhãn "ĐÃ DỪNG", không còn `AudioTrack` |
| S1, S5, S6, S7, S9, S10 | Mở được, không thấy crash. S9 camera đen (emulator headless), chưa quét mã |

### Chưa đạt / chưa kiểm
- **Phát MP3 thành công: chưa kiểm.** Fixture cache cũ không được phục vụ (503, kể cả khi đặt region/key giả). Nghi hash không còn khớp, chưa xác minh.
- Chưa chụp S2, S4 (bản đồ đang thuyết minh), S5b. Chưa chạm trực tiếp marker trên bản đồ tour. Chưa thử "Thử lại".
- Mới so ảnh Figma bằng mắt cho S3 và S8; các màn khác chưa đối chiếu.

### Đã sửa (chưa build, chưa chạy thử)
- `Services/TourRouteService.cs`: thêm header `User-Agent: FoodGuideApp/1.0`. Logcat cho thấy OSRM trả **403 Forbidden**; thiếu User-Agent là **giả thuyết**. Lead cần build lại và mở tour để xác nhận.

### Lệch thấy được (chưa sửa)
- Thanh trạng thái màu tím mặc định ở mọi màn; radio ở Cài đặt cũng tím.
- Tour: mô tả ghi "1,5 km" nhưng thẻ tính 550 m (đường thẳng); Figma ghi 735 m.
- S9: khung ngắm chỉ hiện một phần các góc.
- Danh sách quán quay vòng hơn 8 giây mới hiện; khoảng cách ghi "Chưa rõ" (GPS tắt).

### Lệnh bị chặn quyền (không thử cách khác)
1. `printenv ANDROID_...`.
2. Lệnh `ls`/`find` có biến, và lệnh gộp `curl; netstat`.
3. Lệnh gộp `cd tmp-38 && dotnet build ... -p:ApplicationId=...verify38; echo`. Vì vậy cũng không build lại sau khi sửa.
4. `node scratchpad/mp3-fixture.cjs` (tạo lại fixture MP3).

### Ghi chú
- AVD đã có sẵn app ký khóa khác (`INSTALL_FAILED_UPDATE_INCOMPATIBLE`). Đã gỡ **chỉ trong phiên `-read-only`**, dữ liệu AVD gốc không đổi.
- API tạm khởi động lại một lần với `AzureTts:Region/Key` giả; không gọi được Azure thật.
- Đã build `WebAPI` (0 lỗi, 0 cảnh báo). Chưa chạy `dotnet test`.
- Đã tắt emulator, API tạm và adb server do tôi mở. Không đụng 5200, 5210, ngrok, DB thật.

### Evidence `.lead/evidence/38/`
Ảnh `s1`, `s3`, `s5`-`s10`; `TONG-HOP.mp4` (một đoạn tối đa 170 giây, quay từ màn chi tiết tour; tôi chưa mở xem lại). `notes.md` là ghi chú cũ của task 38.
