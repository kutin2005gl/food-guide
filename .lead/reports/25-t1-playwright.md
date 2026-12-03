## Report: 25 (T1)

- **Summary** — Added Playwright coverage for 11 WebAdmin pages at 375 × 812 and 1280 × 800. Verified 30 test videos and 22 full-page screenshots. All measured touch targets met 44 × 44 CSS px, and no page overflowed horizontally.
- **Files changed** — [E2E suite and README](D:/DoAnTMAT/feature_update/wt-codex-t1-e2e/tests/e2e/README.md), `.gitignore`, and the [lead report](D:/DoAnTMAT/feature_update/wt-codex-t1-e2e/.lead/reports/25-t1-playwright.md). Changes are uncommitted for the lead.
- **Commands run and results** — `npm ci` and Chromium installation succeeded. `npm test` ran all 30 cases: **26 passed, including all 8 functional flows, and 4 page audits failed on axe findings**. Both .NET builds succeeded, and **68/68 .NET tests passed**. NuGet restore used a temporary loopback relay to work around the sandbox’s TLS failure.
- **Open issues for the lead** — Tour create and update returned HTTP 500 on both viewports. Reopening the list confirmed that the tour and its reordered stops persisted. The POI map sometimes needed **Căn giữa** after retry or navigation. The [Playwright report](D:/DoAnTMAT/feature_update/wt-codex-t1-e2e/.lead/evidence/t1/playwright-report/index.html) includes the recordings and screenshots for these issues and the axe findings.

## Vòng 2

Spec `@demo` ghi một phiên Chromium 1280 × 800 theo thứ tự Đăng nhập → Tổng quan → Điểm đến (thêm và sửa POI) → Tour (tạo tour hai POI và đảo thứ tự) → Mã QR → Thống kê → Giám sát → Tài khoản → Đăng xuất. Các trang chính có khoảng dừng một giây. Các test khác dùng `retain-on-failure`.

- Video tổng hợp: [TONG-HOP.webm](../evidence/t1/TONG-HOP.webm).
- Ảnh toàn trang, ảnh luồng và dữ liệu audit: [test-results](../evidence/t1/test-results/).
- Báo cáo chi tiết: [Playwright HTML](../evidence/t1/playwright-report/index.html) và [results.json](../evidence/t1/results.json).

### Bốn phát hiện axe từ Vòng 1

| Trang và viewport | Rule và phần tử | Trước | Sau |
| --- | --- | --- | --- |
| Tài khoản, laptop | `color-contrast`, 2 nhãn Admin `.fg-stamp-accent` | Chữ `#c8431f` trên nền xấp xỉ `#f8e8e4`, 4,14:1 | Chữ `#1c1a16` trên cùng nền, 14,66:1 |
| Tài khoản, phone | `color-contrast`, 2 nhãn Admin `.fg-stamp-accent` | Chữ `#c8431f` trên nền xấp xỉ `#f8e8e4`, 4,14:1 | Chữ `#1c1a16` trên cùng nền, 14,66:1 |
| Điểm đến, laptop | `color-contrast`, 1 nhãn “Đang chọn” trong `.poi-card` | Chữ `#c8431f` trên nền xấp xỉ `#f8e8e4`, 4,14:1 | Chữ `#1c1a16` trên cùng nền, 14,66:1 |
| Giám sát, phone | `scrollable-region-focusable`, 1 vùng `.table-responsive` của bảng “Chi tiết theo ngày” | Vùng cuộn ngoài thứ tự Tab | `tabindex="0"`, `role="region"` và `aria-labelledby` trỏ đến tiêu đề “Chi tiết theo ngày” |

Cả bốn phát hiện có mức **serious** ở Vòng 1. Hai kiểu chữ dùng màu từ token hiện có và giữ viền accent. Các file WebAdmin đã đổi gồm `Components/Pages/Users.razor.css`, `Components/Pages/Pois.razor.css` và `Components/Pages/Monitoring.razor`.



### Bản đồ POI

Qua các lượt đối chiếu, bản đồ cần **Căn giữa** sau khi quay lại từ Tổng quan và sau khi bấm **Thử lại** trên cả phone lẫn laptop. Danh sách POI đã tải. Sau khi bấm **Căn giữa**, marker hiện lại. Spec demo dùng cùng bước phục hồi khi cần và ghi ảnh trước khi bấm.

Nguyên nhân khả dĩ nằm ở `fgPoiMap.render`. Khi DOM thay container, Leaflet tạo map mới ở vị trí mặc định nhưng `lastFitKey` vẫn giữ danh sách ID cũ. Nếu POI tải xong sau lần render đầu, `fitBounds` nhận `false` và khóa không đổi nên chưa fit theo marker. `invalidateSize()` chạy sau 60 ms để cập nhật kích thước, còn nút **Căn giữa** gọi lại với `fitBounds: true`. Vòng này giữ nguyên mã xử lý bản đồ.

Một lượt chạy cũng ghi nhận `ObjectDisposedException` ở `Pois.SyncMapAsync` khi test điều hướng khỏi Điểm đến ngay sau đăng nhập. Spec chờ Leaflet dựng marker trước khi rời trang để tránh rời đi giữa tác vụ JS interop.

### Môi trường và lệnh xác minh

- `dotnet build WebAdmin` thành công với 0 lỗi. MSBuild phát cảnh báo `NU1510` cho tham chiếu `Microsoft.Extensions.Http`.
- `dotnet test tests/WebAPI.Tests` đạt 71/71.
- `npm ci` thành công trên bản sao sạch của manifest và lockfile trong thư mục tạm. Lệnh trong worktree gặp `EPERM` khi npm dọn `node_modules` có sẵn. Phiên bản dependency đang dùng khớp manifest.
- `npx playwright install chromium` thành công với bộ nhớ đệm trình duyệt trong thư mục tạm. Các lệnh .NET dùng cấu hình và bộ nhớ đệm NuGet tạm do sandbox từ chối đọc cấu hình người dùng.
- Sandbox chặn lệnh dọn trực tiếp trong PowerShell. Playwright dọn thư mục test-results khi bắt đầu và thay báo cáo HTML và JSON bằng kết quả của lượt mới.
- Worktree thiếu `PRODUCT.md`. Các sửa đổi giao diện dùng token từ `DESIGN.md` và CSS cô lập theo trang.

### Kết quả lượt nghiệm thu cuối

- `npm test` đạt **31/31** trong khoảng 2 phút, gồm 22 audit trang, 8 luồng chức năng và 1 demo. Cả 22 audit axe theo tag `wcag2a` và `wcag2aa` đều sạch. Không có tràn ngang hoặc mục tiêu chạm được đo nhỏ hơn 44 × 44 CSS px. Có đủ 22 ảnh toàn trang.
- Tour POST và PUT trả đúng HTTP 200. DTO chứa đúng ID, tên và thứ tự của hai POI ở cả hai viewport. Trang đăng nhập không có sidebar, thanh điều hướng dưới hoặc link “Tổng quan” khi chưa xác thực.
- Đầu ra có đúng một video WebM, dài 17,84 giây, kích thước 1280 × 800. Các bài khác dùng `retain-on-failure`.
- Lượt cuối tái hiện tình trạng thiếu marker sau **Thử lại** trên cả hai viewport. Ảnh `poi-map-after-retry.png` nằm trong thư mục bài test trạng thái POI của từng viewport.
