## Report: 70-seed-area-readme

Model: claude-sonnet-5-5. Chưa commit (theo brief).

- Summary:
  - Database mới giờ có khu "Phố ẩm thực Vĩnh Khánh": tỉnh "Thành phố Hồ Chí Minh", loại `pho_am_thuc`, đã duyệt, active, tâm = trung bình 7 quán, bán kính 80 m (bằng mức `tools/import-food-streets` dùng cho phố), mô tả và bài thuyết minh 6 ngôn ngữ. 7 quán là con của khu và cùng tỉnh. Khu không nằm trong tour.
  - `StageUpsert` trên database có sẵn không đổi: không tạo khu, chỉ gắn quán khi khu đã tồn tại. `tools/update-real-db` không sửa.
  - Chụp lại ảnh README (12 bài; `admin-home.png` không đổi). Điểm đến bản laptop: khu đang mở, thấy danh sách và bản đồ. Nội dung và Audio: chọn "Quán Ốc Vũ". Giám sát: chụp với `AzureTts__Key=` rỗng.
  - Ảnh Duyệt dữ liệu trước đây hiện slug `can-tho`, `da-nang`: đã đổi dữ liệu demo trong spec sang tên tỉnh đầy đủ.
- Files changed:
  - `WebAPI/Data/VinhKhanhSeeder.cs`, `WebAPI/Data/VinhKhanhContent.cs`
  - `tests/WebAPI.Tests/VinhKhanhSeedTests.cs` (+1 test khu), `PoiHierarchyTests.cs` (test "never creates it" giờ chạy trên database có sẵn), `AccountsByAreaTests.cs` (3 khu, kiểm tra khu seed có 7 quán)
  - `tests/e2e/specs/readme-shots.spec.ts`, `fixtures.ts` (`seededArea`), `journeys.ts` (comment), `tests/e2e/README.md`
  - `README.md` (§6 mô tả seed, §11 chú thích), `docs/images/screenshots/admin-*.png`
- Commands run + result:
  - `dotnet build FoodGuide.Tests.slnx`: 0 warning, 0 error.
  - `dotnet test FoodGuide.Tests.slnx`: 209 passed, 0 failed.
  - `CI=1 AzureTts__Key=dummy npm test -- --grep-invert @readme`: 59 passed (log có lỗi dịch từ dịch vụ ngoài, test vẫn pass).
  - `CI=1 AzureTts__Key=dummy npm test -- --grep @readme`: 12 passed, 8 skipped (trang chỉ chụp laptop).
  - `CI=1 AzureTts__Key= npm test -- --grep "Giám sát @readme"`: 1 passed.
- Open issues / questions for lead:
  1. **Geofence trên app:** app MAUI chọn POI theo Priority (API luôn trả 1) rồi theo khoảng cách. Tâm khu cách "Quán Ốc Thảo" khoảng 35 m, nên ở một phần vòng 25 m của quán (phía gần tâm khu) app sẽ phát bài của khu thay vì bài của quán. Đứng ngay tại quán thì vẫn phát bài quán. Gợi ý task sau: ưu tiên quán hơn khu (ngoài scope: không sửa MAUI).
  2. `docs/PRD.md` (và `docs/prd/tong-quan.html`) có mục kiểm tra "Đã tải 7 POI"; trên database mới sẽ là 8. Chưa sửa (ngoài scope).
  3. Database dev đã tạo trước đây không tự có khu; muốn thấy thì xóa file DB để seed lại (không làm trong task này).
  4. Ảnh Tour: nhãn tính được "≈ 550 m" (đường chim bay) còn mô tả tour ghi "khoảng 740 m". Có từ trước.
  5. Ảnh Điểm đến bản phone vẫn là đầu trang (thấy "1 khu · 7 quán", chưa tới danh sách). Ảnh Tài khoản liệt kê theo tên nên khu Vĩnh Khánh nằm dưới mép màn hình.
