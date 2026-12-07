## Report: 43e — kiểm lại mục 4 sau khi sửa theo 43d

Ngày 2026-12-04. HEAD `d8d156d` + thay đổi chưa commit trong `tour-map.html` (`retryTiles()` dùng `tileLayer?.remove().addTo(map)`). Chỉ test, không sửa code, không commit.

- Summary:

| Mục | Kết quả |
|---|---|
| "Thử lại" vẽ lại tile tour (1 lần, vì đã PASS) | **PASS** |
| Mở tour online bình thường (sau `pm clear`) | **PASS** |

  Mục 4: `pm clear` → mở app online → tab Tour → tắt wifi + data → mở chi tiết tour (nền trắng, "LỘ TRÌNH ƯỚC LƯỢNG", thẻ lỗi) → bật mạng, ping được `tile.openstreetmap.de`, chờ 10 s → bấm "Thử lại". Ảnh chụp khoảng 18 s sau khi bấm: tile hiện, lộ trình 740 m, có "OSRM", thẻ lỗi ẩn. Không zoom, không thoát ra vào lại. Ngay trước khi bấm, dù mạng đã có, nền vẫn trắng (`v3-03`), nên tile hiện là sau thao tác "Thử lại".

  Đối chứng online: tile, lộ trình 740 m, OSRM.

- Files changed: không sửa code. Thêm report này và evidence trong `.lead/evidence/43/`.
- Commands run + result:
  - `dotnet build mobile-app/FoodGuideApp/FoodGuideApp.csproj -f net9.0-android -c Debug -p:ApiBaseUrl=http://10.0.2.2:5841`: 0 error, 11 warning.
  - Không chạy `dotnet test` (task chỉ test trên emulator).
  - API tạm 5841: `../tmp-43/api/app` dùng lại, DB `../tmp-43/api/foodguide-43c.db`, key Azure giả và `Jwt:Key` giả. `GET /api/tour` trả 200.
  - AVD `foodguide_api35` `-read-only`; `adb install -r`, `cmd package compile -m speed`, `hide_error_dialogs=1`, `pm clear` 2 lần.
- Bằng chứng (`.lead/evidence/43/`):
  - `v3-00-start`, `v3-01-tour-list`, `v3-02-offline`, `v3-03-online-before-retry`, `v3-04-after-retry-20s`, `v3-05-online-control` (`.png`).
  - `TONG-HOP-v3.mp4` (khoảng 2,5 MB, quay liên tục, 540x1170). Chưa phát lại để kiểm.
- Dọn dẹp: đã tắt emulator, API tạm 5841 và adb server do mình mở. Không đụng 5200, 5210, ngrok, DB thật. `tmp-43`, `global.json` còn nguyên.
- Open issues / questions for lead:
  - Thay đổi `retryTiles()` vẫn chưa commit; lead quyết định commit.
