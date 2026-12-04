# 39 — Lỗi dịch đè text gốc (backend)

Model: gpt-6.2-sol, effort high.

## Goal
Backlog: auto-translate / TTS flow có thể ghi đè nội dung gốc (tiếng Việt, hoặc bản dịch đã sửa tay) của POI. Tìm đúng đường gây lỗi, viết test tái hiện (đỏ), sửa (xanh).

## Context
Đọc: WebAPI/Controllers/TranslationController.cs, TtsController.cs, PoiController.cs, AudioController.cs, WebAPI/Services/TranslateService.cs, Models/Entities/{Poi,Translation}.cs, nơi WebAdmin gọi các endpoint này, README §13, docs/ROADMAP.md, các test hiện có.

## Scope
Được sửa: WebAPI/, test project của WebAPI, Shared/ (chỉ khi bắt buộc). Giữ route và contract hiện có.
Không sửa: mobile-app/, UI WebAdmin, DB thật (WebAPI/FoodGuide.db), không gọi dịch vụ dịch/Azure thật (mock trong test).
Nếu không tái hiện được lỗi: KHÔNG sửa code, ghi rõ trong report các đường đã kiểm.

## Acceptance
- `dotnet build` và `dotnet test` của API pass, không warning mới.
- Có test mới fail trước khi sửa, pass sau khi sửa.
- Không đụng API 5200, dashboard 5210, ngrok; không dừng process không do mình mở. Không commit (lead commit).
- Cùng một lỗi sau 2 lần thử thì dừng, viết mục "Cần hỗ trợ".

## Report
Nguyên nhân (file:line), file đã sửa, lệnh đã chạy + kết quả, việc còn mở.

## Vòng 2 (lead)
Lead đã `dotnet restore` sẵn trong worktree. Luôn dùng `--no-restore` (build/test). Không đổi package.
Report vòng 1 tìm ra 2 đường: TranslationController.cs:96 (auto-translate upsert đè bản dịch đã có, kể cả tiếng Việt / bản sửa tay) và TtsController.cs:60 (TTS sync ghi lại text cache cũ của dashboard). Viết test tái hiện, sửa, chạy cả `dotnet test` project WebAPI.Tests.

## Vòng 3 (lead review)
Giữ hành vi sản phẩm "sửa bản gốc tiếng Việt thì dịch lại các ngôn ngữ khác". Quy tắc POST /api/translation:
1. Ngôn ngữ lưu là `vi` (so sánh không phân biệt hoa thường/khoảng trắng): auto-translate upsert mọi ngôn ngữ khác như trước (cập nhật bản đã có).
2. Ngôn ngữ lưu khác `vi`: KHÔNG bao giờ đè bản đã có (kể cả vi), chỉ điền ngôn ngữ còn thiếu (như bản hiện tại).
3. Trong trường hợp 1, nếu một ngôn ngữ đích được sửa tay TRONG LÚC đang dịch thì giữ bản sửa tay.
4. Bản dịch lỗi: kiểm `TranslateService` fallback trả về text gốc khi lỗi — không được đè bản dịch đã có bằng text gốc đó.
Phần TTS sync giữ nguyên. Message trả về mô tả đúng từng trường hợp (tiếng Việt). Thêm/sửa test cho 1, 2, 4; `dotnet test --no-restore` pass hết, không warning mới.

## Vòng 4 (lead review)
1. BỎ hoàn toàn bảng `TranslationEdits`, class `TranslationEdit`, `Translation.Edit`, `OnModelCreating` liên quan, 2 file migration mới; `git checkout -- WebAPI/Migrations/AppDbContextModelSnapshot.cs WebAPI/Models/Entities/Translation.cs`. Không đổi schema.
2. Phát hiện sửa tay đồng thời chỉ bằng so sánh text (UPDATE ... WHERE Id AND Text = text cũ, và nguồn vi vẫn còn đúng text vừa lưu). Trường hợp "lưu tay mà text không đổi" chấp nhận bỏ qua; bỏ test chỉ phục vụ trường hợp đó.
3. Giữ code gọn: không thêm gì ngoài các quy tắc ở Vòng 3. `dotnet build` + `dotnet test --no-restore` pass, không warning mới.
