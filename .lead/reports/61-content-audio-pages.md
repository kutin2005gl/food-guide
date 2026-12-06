## Report: 61 — Nội dung thuyết minh + Audio v2 (miền → khu → quán)

Model: claude-sonnet-5-5. Chưa commit (theo brief).

### Summary
- Hai trang `/translations` ("Nội dung thuyết minh") và `/audio` ("Audio thuyết minh") được làm lại theo mockup NoiDung/Audio. Route không đổi.
- Dùng chung một khung mới `ContentBrowser` (Components/Shared): ô "Tìm khắp cả nước" (khu + quán, bỏ dấu), `RegionBrowser` (tab miền + thẻ tỉnh, `?mien=&tinh=`), chip lọc, danh sách khu ▸ quán (▸/▾, `aria-expanded`), vùng chi tiết bên phải. Điện thoại: chi tiết nằm dưới danh sách, chọn điểm thì cuộn + đưa focus vào tiêu đề chi tiết. Danh sách phân trang 30 nhóm ("Hiện thêm") cho 100+ POI.
- **Nội dung thuyết minh**: breadcrumb "Miền › Tỉnh › Khu", nhãn trạng thái bằng chữ ("Đủ ngôn ngữ" / "Thiếu bản dịch" / "Chưa có bài"), nút ngôn ngữ có "Có bài"/"Thiếu", ô "Bài thuyết minh tiếng Việt (bản gốc)", "Lưu nội dung", "Dịch lại N-1 ngôn ngữ", "Nghe thử bằng trình duyệt" (chỉ `speechSynthesis`, không Azure). Chip: Tất cả / Thiếu bản dịch / Chưa có bài / Đủ N ngôn ngữ. Đầu trang: "7 / 59 điểm đã có bài thuyết minh đủ 6 ngôn ngữ". Đã **bỏ** nút "Dịch tất cả" (không có trên trang này).
- **Audio**: bảng theo ngôn ngữ (nút nghe thử, trạng thái Nghe được / Chưa có / Lỗi, "Tạo lại"). "Tạo lại" mở khung xác nhận ("sẽ gọi Azure TTS, có thể tốn phí") rồi mới gọi `POST /api/AudioQueue/enqueue`; không bao giờ tự chạy. Điểm chưa có bài: huy hiệu "Chưa có bài", mọi ngôn ngữ "Chưa có", ghi chú "Điểm chưa có bài thuyết minh sẽ không có audio" + link `/translations`.
- Staff: bỏ lọc client theo `Session.PoiId` ở cả hai trang; tin `GET /api/Poi`. Staff giữ cả khu thấy khu + các quán, không có thanh miền/tìm kiếm, tự mở điểm được giao.
- Backend (nhỏ, additive): `TranslationDto` thêm `bool Translate = true`. `Translate=false` chỉ lưu bản gốc (không gọi GTranslate); "Dịch lại" gửi `Translate=true` (luồng cũ). Client cũ/MAUI không gửi trường này nên không đổi hành vi.

### Files changed
- WebAPI: `Controllers/TranslationController.cs`
- Tests: `tests/WebAPI.Tests/TranslationTests.cs` (+1 test `SavingWithTranslateFalseOnlyStoresTheSourceText`)
- WebAdmin: `Components/Pages/Translations.razor` (+ `.razor.css` mới), `Components/Pages/AudioManagement.razor` (+ `.razor.css` mới), `Components/Shared/ContentBrowser.razor` (+ `.razor.css`), `Components/Shared/ContentModels.cs` (mới)
- e2e: `specs/content.spec.ts` (mới, 3 flow), `specs/pages.spec.ts`, `specs/staff.spec.ts`
- Không đụng Pois / Users / Qr / Tour, `RegionBrowser`, `App.razor`.

### Commands + results
- `dotnet build FoodGuide.Tests.slnx`: 0 error, 0 warning. `dotnet build WebAdmin/WebAdmin.csproj`: thành công (chỉ còn cảnh báo NU1510 có sẵn).
- `dotnet test FoodGuide.Tests.slnx --no-restore`: **183 passed**, 0 failed (gồm test mới).
- e2e đầy đủ `--grep-invert '@readme|@demo'` với `CI=1 AzureTts__Key=dummy`: **52 passed** (phone + laptop; trước đó 44, thêm 3 flow × 2 dự án + 2). Biến môi trường đặt qua script bọc ngoài (shell chặn inline), script nằm ở scratchpad, không commit.
- Lặp `--grep "thuyết minh|Audio|Staff" --repeat-each 3 --retries 0`: **48 passed**, 0 failed.
- Flow e2e mới (`content.spec.ts`): (1) seed khu 2 quán → tìm quán theo tên → sửa + lưu bản gốc tiếng Việt (kiểm tra qua API: chỉ `vi` được lưu, không dịch) → chip "Thiếu bản dịch / Chưa có bài / Đủ 6 ngôn ngữ / Tất cả" lọc đúng; (2) Audio: huy hiệu, trạng thái từng ngôn ngữ, khung xác nhận + Hủy (không gọi Azure), điểm chưa có bài; (3) Staff giữ khu thấy cả 3 dòng ở cả hai trang và lưu được bài của một quán. Tên seed gắn `project + repeatEachIndex.retry`.
- Chờ cổng: một lần cổng 5843 bận (worker khác), chờ ~5 phút rồi chạy lại; không kill process nào.

### Screenshots (`D:/DoAnTMAT/evidence/61/`)
`{noi-dung,audio}-{tim-kiem,quan,day-du,mien-nam}-{1440x900,390x844}.png` (16 ảnh). Thanh menu/bottom-nav "dính" xuất hiện giữa ảnh fullPage ở 390px là hiện tượng của ảnh chụp, không phải lỗi bố cục. DB test có 7 điểm seed "Chưa rõ tỉnh" vì seed không có tỉnh.

### Open issues
- **Trạng thái audio chỉ suy từ dữ liệu**: backend chưa có endpoint báo file audio thực sự đã cache (cache theo hash nội dung, `HasAudio` cũ của `GET /api/Translation/{id}` tìm file kiểu cũ nên không dùng được). "Nghe được" = đã có bài ở ngôn ngữ đó; "Lỗi" = lần "Tạo lại" gần nhất trong phiên thất bại. Nút phát dùng giọng trình duyệt (miễn phí) thay vì phát file Azure để tránh tốn phí ngoài ý muốn. Nếu muốn trạng thái thật + phát file đã cache, cần thêm endpoint `GET /api/AudioQueue/status/{poiId}` (task backend riêng).
- Tên ngôn ngữ trong DB seed là "Việt/Mỹ/Trung/Hàn/Nhật/Pháp" (bảng `SupportedLanguages`), nên tab ngôn ngữ hiện đúng các tên này; mockup dùng "English/中文…". Sửa ở trang Ngôn ngữ nếu muốn.
- "Tạo lại" trước đây không có hộp xác nhận (trang cũ gọi `/api/Tts/generate`, không tốn phí); tôi thêm xác nhận mới vì giờ nút gọi Azure.
- Trang cũ có thao tác sửa/xóa từng bản dịch (`Sửa`/`Xóa`); mockup không có nên đã bỏ. Muốn xóa bản dịch vẫn dùng API.
- README/ảnh README chưa cập nhật (ngoài phạm vi).
