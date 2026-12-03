# 24 (A1): app khách MAUI theo DESIGN.md (agy)

- **Goal:** áp dụng mục "App khách (MAUI)" trong `DESIGN.md` cho màn chính app MAUI. CHỈ giao diện sáng, không làm dark mode (không dùng AppThemeBinding cho dark).
- **Context:** `DESIGN.md`, `PRODUCT.md`, `mobile-app/FoodGuideApp/MainPage.xaml`, `MainPage.xaml.cs` (logic tracking/TTS khoảng dòng 600-900, `audioManager`), `Resources/Styles/Colors.xaml`, `Styles.xaml`.
- **Scope (chỉ các file này):** `mobile-app/FoodGuideApp/MainPage.xaml`, `MainPage.xaml.cs` (chỉ phần cập nhật UI và handler nút Dừng; KHÔNG đổi logic geofence/khoảng cách/chọn POI), `Resources/Styles/Colors.xaml`, `Resources/Styles/Styles.xaml`.
- **Không đụng:** WebAPI, WebAdmin, Services/, trang MAUI khác, csproj. Không thêm package. Không chạy lệnh shell (lead tự build).
- **Việc:**
  1. Colors.xaml: thêm token sáng giống web: Bg `#faf6ee`, Surface `#ffffff`, Ink `#1c1a16`, Muted `#5d574c`, Primary `#00704a`, PrimaryInk `#ffffff`, Accent `#c8431f`. Styles: thẻ viền 2px Ink, bo 6.
  2. MainPage: bản đồ ở trên chiếm >= 55% chiều cao; dưới là thẻ POI gần nhất (tên, khoảng cách dạng số mono).
  3. Khi app tự phát TTS (vào bán kính POI): hiện tem "ĐANG THUYẾT MINH" (màu Accent) + tên POI + nút "Dừng" lớn (>= 48dp, Primary) gọi `audioManager.StopCurrent()` và ẩn tem. Khi phát xong/dừng/dừng theo dõi: ẩn tem (sửa luôn bug nhãn LIVE còn sau khi dừng theo dõi nếu nằm trong MainPage). Nút nghe tay giữ lại nhưng là nút phụ.
  4. Chữ giao diện tiếng Việt. Ghi rõ trong report cách bạn biết khi nào TTS bắt đầu/kết thúc (event hay await).
- **Acceptance:** lead chạy `dotnet build mobile-app/FoodGuideApp -f net9.0-android` 0 error.
- **Report:** 5-10 dòng: file đổi, tên control/handler mới (để A2 test), điểm chưa làm.
