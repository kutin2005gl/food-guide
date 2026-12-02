# DESIGN — Food Guide (hybrid "Giấy gói" + "Bản đồ")

Quy tắc giao diện khác (tiếng Việt, route giữ nguyên, WCAG AA, phone + laptop) ở `PRODUCT.md`.

## Ý tưởng
Công cụ bản đồ của người đi ăn: bố cục theo bản đồ/tour (từ C) + viền đậm, tiêu đề đậm, nhãn kiểu tem (từ A). Sáng ấm là mặc định cho nội dung; dark mode là toggle.

## Token (CSS variables, đặt ở `:root` và `[data-theme="dark"]`)
| Token | Light | Dark | Dùng cho |
|---|---|---|---|
| `--fg-bg` | `#faf6ee` | `#14120f` | nền trang (giấy ấm) |
| `--fg-surface` | `#ffffff` | `#1e1b17` | thẻ, bảng |
| `--fg-ink` | `#1c1a16` | `#f3ede2` | chữ chính, viền đậm |
| `--fg-muted` | `#5d574c` | `#b9b1a2` | chữ phụ (>= 4.5:1) |
| `--fg-primary` | `#00704a` | `#2fb98a` | hành động chính, active |
| `--fg-primary-ink` | `#ffffff` | `#06231a` | chữ trên nút primary |
| `--fg-accent` | `#c8431f` | `#ff7a4d` | tem LIVE/cảnh báo, "Đang thuyết minh" |
| `--fg-border` | `2px solid var(--fg-ink)` | cùng | viền thẻ/nút (A) |
| `--fg-radius` | `6px` | cùng | bo góc nhỏ |
| `--fg-shadow` | `3px 3px 0 var(--fg-ink)` | `3px 3px 0 #000` | bóng cứng của thẻ |

## Chữ
- Tiêu đề: `Be Vietnam Pro` 700–800 (hỗ trợ tiếng Việt), thân: `Be Vietnam Pro` 400/500. Toạ độ, ID, số liệu, radius: `JetBrains Mono` (hoặc `ui-monospace`). Font tự host hoặc fallback hệ thống, không phụ thuộc CDN lúc demo offline.
- Cỡ: 14 thân (phone 16), h1 28/32, h2 20, nhãn tem 12 UPPERCASE letter-spacing .06em.

## Thành phần
- **Thẻ**: nền surface, viền 2px ink, radius 6, shadow cứng. Hover: dịch 1px + shadow 2px.
- **Nút primary**: nền primary, chữ primary-ink, viền ink. **Nút phụ**: nền surface, viền ink. Focus: outline 3px accent, offset 2px.
- **Tem trạng thái**: viền 2px, chữ mono 12px UPPERCASE, hơi nghiêng -2deg (Đang phát, Đã kiểm duyệt, LIVE).
- **Bản đồ**: chiếm vùng chính ở trang POI/Tour/Giám sát; panel danh sách bên cạnh (laptop) hoặc bottom sheet (phone).
- **Trạng thái**: loading = skeleton khối viền đứt; empty = minh hoạ chữ + hành động; error = thẻ viền accent + nút "Thử lại".
- **Điều hướng** tiếng Việt: Tổng quan, Điểm đến, Tour, Mã QR, Thống kê, Giám sát, Tài khoản. Sidebar (laptop) / thanh dưới (phone).

## App khách (MAUI)
Bản đồ ở trên (>= 55% chiều cao), dưới là thẻ POI gần nhất. Khi tự phát TTS: tem "ĐANG THUYẾT MINH" + nút Dừng lớn (>= 48dp). Nút nghe tay là phụ. Cùng token màu như web.

## Trợ năng
Tương phản >= 4.5:1 (chữ), 3:1 (viền/icon); mục tiêu chạm >= 44px; tôn trọng `prefers-reduced-motion` và `prefers-color-scheme` (toggle ghi đè, lưu localStorage).
