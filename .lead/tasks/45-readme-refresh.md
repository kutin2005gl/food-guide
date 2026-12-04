# 45 — README cho CV (rà lại, không viết lại từ đầu)

## Goal
README.md phản ánh đúng code hiện tại và đọc tốt với nhà tuyển dụng.
- Thêm gần đầu một mục "Highlights" 4-6 gạch đầu dòng (điểm kỹ thuật đáng kể, mỗi dòng phải kiểm được trong code).
- Rà Features / Architecture / API reference / Configuration / Limitations với code hiện tại. Mới gần đây: app phát MP3 server có fallback TTS, tracking chạy nền Android/iOS, cache offline POI + Tour, lộ trình đi bộ thật (OSRM) có fallback ước lượng, thử lại bản đồ, hàng đợi analytics khi offline; lưu bản vi thì dịch lại, lưu ngôn ngữ khác chỉ điền bản thiếu; Playwright e2e + CI + IPA không ký.
- Demo: thêm ảnh màn Tour: chép D:/DoAnTMAT/evidence/43/v3-04-after-retry-20s.png vào docs/images/screenshots/app-tour.png.
- Giữ tiếng Anh như hiện tại, mục lục khớp, link nội bộ đúng. Không bịa số liệu (coverage, số test phải đếm/chạy được; không chắc thì không ghi). Không ghi URL ngrok, key, đường dẫn máy cá nhân.
## Files allowed
README.md, docs/images/screenshots/app-tour.png.
## Acceptance
Mọi đường dẫn ảnh/file trong README tồn tại. Không commit.
## Report
Summary, files changed, những điểm đã kiểm bằng code, open issues.
