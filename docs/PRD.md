# PRD: Food Guide (Thuyết Minh Ẩm Thực)

| | |
| --- | --- |
| Phiên bản | 1.0, viết lại từ code ngày 2026-12-03 |
| Trạng thái | Mô tả **sản phẩm hiện có**. Mục nào chưa làm thì ghi rõ "chưa làm". |
| Sơ đồ | [diagrams.md](diagrams.md) (kiến trúc, use case, activity, sequence, ERD) |
| Dùng cho | (1) thiết kế lại UI app trên Figma, (2) checklist khi test thật ở phố Vĩnh Khánh |

Mục lục: [1. Tổng quan](#1-tổng-quan-và-vấn-đề) · [2. Người dùng](#2-người-dùng) · [3. Phạm vi](#3-phạm-vi) · [4. Chức năng](#4-danh-sách-chức-năng) · [5. User flow](#5-user-flow-chính) · [6. Phi chức năng](#6-yêu-cầu-phi-chức-năng) · [7. Checklist thực địa](#7-checklist-test-thực-địa-vĩnh-khánh) · [8. Màn hình cho Figma](#8-màn-hình-app-cho-figma) · [9. Rủi ro và câu hỏi](#9-rủi-ro-và-câu-hỏi-mở)

## 1. Tổng quan và vấn đề

**Vấn đề.** Khách đi phố ẩm thực (ví dụ phố Vĩnh Khánh, Quận 4, TP.HCM) không biết câu chuyện và món nổi bật của từng quán, nhất là khách nước ngoài. Biển hiệu chỉ có tiếng Việt, chủ quán không có thời gian giới thiệu.

**Giải pháp.** Một hệ thống thuyết minh âm thanh theo vị trí:

- **App khách** (.NET MAUI, Android/iOS/Windows): bản đồ các quán (POI); khi khách đi vào bán kính (geofence) của một quán, app **tự đọc thuyết minh** bằng giọng đọc (TTS) của điện thoại, theo ngôn ngữ khách chọn. Khách cũng có thể quét QR ở quán, xem danh sách quán, xem tour.
- **WebAdmin** (Blazor Server): Admin và chủ quán (Staff) quản lý quán, nội dung thuyết minh (tự dịch sang 6 thứ tiếng), tour, mã QR, tài khoản, thống kê.
- **Web API** (ASP.NET Core + SQLite): nguồn dữ liệu chung, có trang landing `/p/{id}` cho người quét QR bằng camera thường.

**Dữ liệu mẫu** (tạo khi DB mới): 7 quán thật trên phố Vĩnh Khánh (toạ độ gần đúng), bán kính 25 m, thuyết minh sẵn 6 ngôn ngữ, 1 tour "Food Tour Vĩnh Khánh – Từ đầu phố đến cuối phố" (~1,5 km).

**Mục tiêu đo được** (dùng số liệu sẵn có trong trang Thống kê/Giám sát):

- Số thiết bị (guest session) dùng app, số lượt mở app, quét QR, nghe thuyết minh.
- Top 5 quán được nghe nhiều nhất, thời gian nghe trung bình mỗi quán.

## 2. Người dùng

Role lấy theo code: tài khoản chỉ có `Admin` và `Staff`; khách không có tài khoản.

| Persona | Mô tả | Cần gì | Dùng |
| --- | --- | --- | --- |
| **Khách tham quan** (Việt hoặc nước ngoài) | Đi bộ dọc phố, cầm điện thoại, có thể mạng 4G yếu | Nghe giới thiệu quán bằng tiếng của mình mà không phải thao tác nhiều | App khách, landing page |
| **Staff** (chủ quầy) | Được Admin tạo tài khoản và **gán đúng 1 quán** (`PoiId`) | Sửa thông tin, ảnh, nội dung thuyết minh, in QR của quán mình | WebAdmin (trang Điểm đến, Nội dung thuyết minh, Audio, Tour (chỉ xem), Mã QR) |
| **Admin** | Người vận hành hệ thống | Toàn quyền: quán, tour, ngôn ngữ, tài khoản, thống kê, giám sát | WebAdmin, Swagger |

## 3. Phạm vi

**Trong phạm vi (đã có trong code):**

- App: bản đồ, theo dõi GPS, tự thuyết minh khi vào geofence, danh sách/chi tiết quán, nghe lại, quét QR, deep link `foodguide://poi/{id}`, tour, 6 ngôn ngữ, cache POI khi mất mạng, analytics ẩn danh.
- WebAdmin: đăng nhập, POI + ảnh, thuyết minh + tự dịch, nghe thử, tour, QR, ngôn ngữ, tài khoản, thống kê, giám sát.
- API: JWT + phân quyền theo role và POI được gán, landing page QR, ảnh QR, TTS server qua Azure (tuỳ chọn), seed dữ liệu Vĩnh Khánh.

**Ngoài phạm vi / chưa làm:**

- Tài khoản khách, đăng nhập khách, đánh giá/bình luận, đặt món, thanh toán.
- App phát **audio MP3 từ server** (`GET /api/Audio/...`): API đã có, **app chưa dùng**; app chỉ dùng TTS của thiết bị.
- Landing page **không đọc thành tiếng** (chỉ hiện chữ).
- Bản đồ offline: tile bản đồ và thư viện Leaflet tải từ internet; mất mạng thì bản đồ trống (danh sách POI vẫn có từ cache).
- Theo dõi nền trên **iOS** (khoá màn hình): chưa cấu hình background location; Android có foreground service.
- Cache tour offline: tour chỉ tải từ API.
- Trường `Priority` của POI: API luôn trả `1`, chưa có chỗ nhập.
- Deploy demo công khai, Docker.

## 4. Danh sách chức năng

Mỗi chức năng có user story và tiêu chí đạt kiểm được. Số liệu (giây, mét) là hằng số trong code tại thời điểm viết.

### 4.1. App khách

#### F-01 Tải danh sách POI, dùng cache khi mất mạng
*Là khách, tôi muốn app có danh sách quán ngay cả khi mạng chập chờn.*

- [ ] Given có mạng, When mở app, Then app gọi `GET /api/poi`, chỉ nhận quán `IsActive`, lưu bản sao vào `poi-cache.json`, dòng trạng thái ghi "Đã tải N POI".
- [ ] Given không có mạng hoặc API lỗi (timeout 12 s), When mở app, Then app đọc cache và dòng trạng thái ghi "Đã tải N POI (cache)".
- [ ] Given chưa từng có cache và không có mạng, Then danh sách rỗng (không crash).
- [ ] POI có toạ độ sai (ngoài -90..90 / -180..180) bị bỏ qua.

#### F-02 Bản đồ
*Là khách, tôi muốn thấy mình và các quán trên bản đồ.*

- [ ] Bản đồ Leaflet (tile OpenStreetMap) hiện marker đỏ cho mỗi quán và vòng geofence (vẽ tối thiểu 80 m để dễ thấy).
- [ ] Quán gần nhất có marker cam to hơn, popup "POI gần nhất".
- [ ] Khi đang theo dõi, chấm xanh là vị trí khách; bản đồ đi theo vị trí mỗi ~4 s.
- [ ] Chạm một quán ở tab POI rồi quay về Trang chủ: bản đồ nhảy tới quán đó.

#### F-03 Theo dõi GPS
*Là khách, tôi muốn bật/tắt việc app theo dõi vị trí của mình.*

- [ ] Bấm "Bắt đầu theo dõi": nếu chưa cấp quyền vị trí thì hiện "Bạn chưa cấp quyền vị trí" và không bắt đầu.
- [ ] Khi đã bắt đầu: hiện tem **LIVE**; Android hiện thông báo foreground service.
- [ ] Mỗi lần lấy vị trí: thử 2 lần (mỗi lần tối đa 6 s); không được thì dùng vị trí cũ nếu dưới 2 phút; 3 lần liên tiếp không có vị trí thì báo "Tín hiệu GPS chưa ổn định...".
- [ ] Thẻ "POI gần nhất" hiện tên quán + "Cách bạn khoảng X m", tem **GẦN NHẤT**; khi chưa có thì tem **ĐANG CHỜ**, nút xem chi tiết bị tắt.
- [ ] Bấm "Dừng theo dõi": tắt LIVE, dừng audio, xoá hàng chờ, tắt foreground service, hiện "Đã dừng theo dõi".

#### F-04 Báo "đang đến gần"
*Là khách, tôi muốn biết mình sắp tới một quán.*

- [ ] Given khoảng cách lớn hơn bán kính nhưng không quá bán kính + 50 m, Then hiện "Bạn đang đến gần: {tên} ({m}m)".
- [ ] Cùng một quán không báo lại trong 20 s.

#### F-05 Tự thuyết minh khi vào geofence
*Là khách, tôi muốn app tự đọc giới thiệu khi tôi bước tới quán, không cần bấm gì.*

- [ ] Given đang theo dõi, When khoảng cách tới quán ≤ `RadiusMeters` của quán, Then app chọn **một** quán: Priority cao hơn trước, rồi gần hơn (lệch ≤ 3 m coi như bằng, giữ quán đang chọn).
- [ ] Khi đang ở quán A mà quán B trở nên tốt hơn, app chỉ đổi sang B nếu B dẫn đầu liên tục ≥ 2 s (chống nhảy do GPS rung).
- [ ] Chỉ phát khi **vừa bước vào** vùng và đã qua **30 s** từ lần phát trước của quán đó; đứng yên trong vùng không phát lặp.
- [ ] Text đọc: ngôn ngữ đang chọn → nếu không có thì tiếng Việt → bản dịch bất kỳ → `Description`. Nếu không có text: hiện "⚠ Không có nội dung thuyết minh cho: {tên}".
- [ ] Nhãn geofence: "Đã vào vùng geofence: {tên} ({m}m)" (xanh) hoặc "Chưa vào vùng geofence" (cam).
- [ ] Gửi analytics `enter_poi` và `listen` cho quán đó.

#### F-06 Hàng chờ audio và TTS
*Là khách, tôi muốn nghe từng bài một, không bị đọc chồng hoặc đọc lặp.*

- [ ] Chỉ phát một bài tại một thời điểm, theo thứ tự.
- [ ] Bỏ qua nếu cùng quán + ngôn ngữ đang phát, vừa xếp hàng dưới 10 s, hoặc vừa phát xong dưới 20 s.
- [ ] Bỏ job đã chờ quá 15 s hoặc không còn là quán hiện tại.
- [ ] Android: xin audio focus trước khi phát; mất focus (vd có cuộc gọi) thì dừng bài đang phát.
- [ ] Khi TTS thật sự bắt đầu: hiện thẻ **ĐANG THUYẾT MINH** + tên quán + nút **Dừng** (cao ≥ 48 dp). Bấm Dừng hoặc rời trang thì ngừng đọc và ẩn thẻ.
- [ ] Nếu TTS "xong" quá nhanh so với độ dài text (thiết bị không có giọng), không đánh dấu đã phát để lần sau thử lại.

#### F-07 Danh sách POI (tab POI)
- [ ] Mỗi thẻ: ảnh (hoặc ô thay thế khi không có ảnh), tên, mô tả theo ngôn ngữ đang chọn, khoảng cách ("Chưa rõ" nếu không có quyền/vị trí; hiển thị m hoặc km), nhãn ngôn ngữ.
- [ ] Không có quán: hiện dòng "không có dữ liệu".
- [ ] Chạm thẻ: mở trang chi tiết quán.

#### F-08 Chi tiết POI và nghe lại
*Là khách, tôi muốn đọc và nghe lại giới thiệu của một quán bất kỳ.*

- [ ] Hiện tên, ảnh (nếu có), mô tả theo ngôn ngữ, ngôn ngữ đang dùng, khoảng cách ("chưa xác định" nếu không biết).
- [ ] Mở trang **không tự phát**; trạng thái "Sẵn sàng phát audio".
- [ ] "Nghe lại": đọc bằng TTS, trạng thái "Đang phát audio..." → "Đã phát xong"; "Dừng" → "Đã dừng audio"; không có giọng → "Lỗi audio: thiết bị chưa có giọng đọc (TTS)".
- [ ] Nghe ≥ 1 s thì gửi analytics `poi_listen` kèm số giây thực nghe.

#### F-09 Quét QR trong app
*Là khách, tôi muốn quét mã ở quán để mở đúng quán đó.*

- [ ] Bấm "Quét QR": xin quyền camera; từ chối thì báo "Bạn chưa cấp quyền camera".
- [ ] Nhận các dạng: `5`, `POI:5`, URL có đường dẫn `/p/5` hoặc `/poi/5` (QR landing do hệ thống tạo đều đọc được).
- [ ] Mã khác: "QR không hợp lệ: {nội dung}". Không lấy được quán từ API: "Không đọc được dữ liệu POI từ API."
- [ ] Hợp lệ: hiện popup "Kết quả QR" (xem rủi ro R-04), ghi `qr_scan`, chuyển sang tab POI và mở chi tiết quán.

#### F-10 Deep link `foodguide://poi/{id}`
- [ ] Android và iOS đăng ký scheme `foodguide`. Mở link khi app đang tắt hoặc đang chạy đều mở chi tiết đúng quán.
- [ ] Link sai định dạng hoặc quán không tồn tại: không làm gì (không crash).

#### F-11 Tour
*Là khách, tôi muốn đi theo một lộ trình gợi ý.*

- [ ] Tab Tour liệt kê tour đang hoạt động; không có tour thì hiện dòng "không có dữ liệu"; lỗi mạng thì hiện hộp thoại lỗi.
- [ ] Chi tiết tour: tên, mô tả, các điểm theo thứ tự 1..n.
- [ ] Chạm một điểm: mở chi tiết quán (cần mạng).
- [ ] Chưa làm: chỉ đường giữa các điểm, đánh dấu điểm đã đi.

#### F-12 Cài đặt: ngôn ngữ và bán kính
- [ ] Chọn 1 trong 6 ngôn ngữ: Tiếng Việt, English, 中文, 한국어, 日本語, Français; bấm "Lưu cài đặt" thì chữ trên app, tab và nội dung thuyết minh đổi theo.
- [ ] Bán kính: nhập hoặc kéo, chỉ lưu khi 5–100 m; sai thì báo "Nên nhập bán kính từ 5 đến 100 mét". Lưu ý: giá trị này **chỉ dùng cho quán không có bán kính**; quán có `RadiusMeters` thì dùng của quán (xem R-03).
- [ ] Sau khi lưu hiện "Đã lưu: ngôn ngữ = .., bán kính = ..m".

#### F-13 Analytics ẩn danh
- [ ] Mỗi máy có một `guest_session_id` (GUID) lưu trong Preferences, gửi qua header `X-Guest-Session-Id`; không gửi tên, email, số điện thoại.
- [ ] Sự kiện: `app_open`, `location` (mỗi 15 s khi theo dõi; server bỏ nếu dưới 30 s), `enter_poi`, `listen`/`poi_listen`, `qr_scan`.
- [ ] Gửi lỗi thì bỏ qua, không làm gián đoạn khách.

### 4.2. WebAdmin

| Mã | Trang | Admin | Staff |
| --- | --- | :---: | :---: |
| F-20 | Đăng nhập `/login` | ✓ | ✓ |
| F-21 | Tổng quan `/` | ✓ | ✓ |
| F-22 | Điểm đến `/pois` | Tất cả, tạo/xoá | Chỉ quán được gán, sửa |
| F-23 | Nội dung thuyết minh `/translations` | ✓ | Quán được gán |
| F-24 | Quản lý Audio `/audio` | ✓ | Quán được gán |
| F-25 | Tour `/tours` | Tạo/sửa/xoá | Chỉ xem |
| F-26 | Mã QR `/qr` | ✓ | Quán được gán |
| F-27 | Ngôn ngữ `/languagesetting` | ✓ | ✗ |
| F-28 | Tài khoản `/users` | ✓ | ✗ |
| F-29 | Thống kê `/analytics` | ✓ | ✗ |
| F-30 | Giám sát `/monitoring` | ✓ | ✗ |

#### F-20 Đăng nhập, đăng xuất, chặn trang
*Là Admin/Staff, tôi muốn đăng nhập để quản lý nội dung.*

- [ ] Sai tài khoản/mật khẩu: "Tên đăng nhập hoặc mật khẩu không đúng."; tài khoản bị khoá: "Tài khoản đã bị khóa. Liên hệ Admin để mở khóa."
- [ ] Đúng: nhận JWT (mặc định 480 phút), chuyển tới `/pois`.
- [ ] Chưa đăng nhập mà vào trang bất kỳ: chuyển về `/login`. Staff vào trang chỉ dành cho Admin: "Bạn không có quyền truy cập trang này."; menu ẩn các mục Admin.
- [ ] Tải lại trang (F5) thì phải đăng nhập lại (phiên lưu trong bộ nhớ, không có cookie).
- [ ] Đăng xuất: về `/login`.

#### F-21 Tổng quan
- [ ] Lối tắt tới các trang: Điểm đến, Nội dung thuyết minh, Audio, Mã QR, Tour, Ngôn ngữ, Giám sát, Thống kê.

#### F-22 Quản lý điểm đến (POI)
*Là Admin, tôi muốn thêm quán mới với toạ độ và bán kính; là Staff, tôi muốn sửa thông tin quán mình.*

- [ ] Danh sách + bản đồ Leaflet; Staff chỉ thấy quán được gán.
- [ ] Tạo/xoá: chỉ Admin. Sửa: Admin hoặc Staff của quán đó; Staff sửa quán khác → API trả 403.
- [ ] Kiểm tra dữ liệu: vĩ độ -90..90, kinh độ -180..180, bán kính không âm (thông báo tiếng Việt).
- [ ] Ảnh: JPEG/PNG/WebP, tối đa 2 MB; ảnh cũ bị xoá khi thay.
- [ ] Xoá quán: xoá luôn bản dịch, file ảnh, các điểm tour chứa quán.

#### F-23 Nội dung thuyết minh và tự dịch
*Là chủ quán, tôi viết giới thiệu một lần bằng tiếng Việt và có ngay 6 thứ tiếng.*

- [ ] Lưu text một ngôn ngữ → API tự dịch (Google Translate qua GTranslate) sang mọi ngôn ngữ khác trong bảng ngôn ngữ, ghi đè bản cũ.
- [ ] Dịch lỗi một ngôn ngữ thì ngôn ngữ đó nhận **text gốc** (ghi đè bản cũ), các ngôn ngữ khác vẫn dịch bình thường.
- [ ] Xoá từng bản dịch.

#### F-24 Quản lý Audio
- [ ] Chọn quán → liệt kê bản dịch; "Nghe thử" đọc bằng giọng của **trình duyệt**.
- [ ] "Đồng bộ" gọi `POST /api/Tts/generate`: chỉ lưu lại text, **không tạo file audio**; thông báo "Đã đồng bộ nội dung. App Mobile sẽ đọc bản mới nhất!".

#### F-25 Quản lý tour
- [ ] Admin tạo/sửa tour: tên bắt buộc, chọn quán theo thứ tự; quán không tồn tại → "Tour chứa POI không tồn tại."; sửa tour cần ít nhất 1 quán.
- [ ] Xoá = xoá mềm (`IsActive = false`), app không còn thấy.
- [ ] Staff chỉ xem.

#### F-26 Mã QR
- [ ] Mỗi quán có QR trỏ tới landing `{PublicBaseUrl}/p/{id}`, kèm toạ độ. (API có thêm QR deep link `foodguide://poi/{id}` nhưng trang này chưa hiển thị.)
- [ ] Nút "Tải QR" tải file PNG để in.
- [ ] `PublicBaseUrl` rỗng thì QR dùng địa chỉ của request (phải đặt URL ngrok khi test bằng điện thoại).

#### F-27 Ngôn ngữ
- [ ] Admin thêm/xoá ngôn ngữ (mã, tên, tên giọng). Danh sách này quyết định các ngôn ngữ được tự dịch ở F-23.
- [ ] Chưa làm: app vẫn chỉ có 6 ngôn ngữ cố định; thêm ngôn ngữ mới không tự hiện trong app.

#### F-28 Tài khoản
- [ ] Admin tạo tài khoản Admin hoặc Staff; mật khẩu ≥ 8 ký tự; Staff chọn quán được gán; trùng tên → "Tài khoản đã tồn tại".
- [ ] Khoá/mở khoá; không thể tự khoá chính mình. Tài khoản bị khoá mất quyền ngay ở request kế tiếp (API kiểm DB mỗi request).

#### F-29 Thống kê
- [ ] Hiện: người dùng đang hoạt động (5 phút), tổng thiết bị, hôm nay, tổng lượt nghe, quét QR, mở app; biểu đồ 7 ngày; top 5 quán nghe nhiều; thời gian nghe trung bình; heatmap vị trí (toạ độ làm tròn 4 số lẻ, ~10 m); 30 sự kiện gần nhất.

#### F-30 Giám sát
- [ ] Hiện: tổng thiết bị, thiết bị hoạt động trong 10 s gần nhất, hôm nay, tổng mở app, quét QR, lượt nghe; bảng theo ngày trong tuần (Thứ 2 → Chủ nhật).

### 4.3. API và web công khai

#### F-40 Xác thực và phân quyền
- [ ] Mặc định mọi endpoint cần đăng nhập; chỉ các endpoint ghi rõ là công khai (đọc POI, tour, ngôn ngữ, bản dịch, audio, QR, landing, gửi sự kiện analytics/usage, login).
- [ ] Gửi token sai lên endpoint công khai → 401 (không bị coi là khách).
- [ ] `Jwt:Key` bắt buộc ngoài Development; CORS chỉ cho origin cấu hình.

#### F-41 Landing page `/p/{id}?lang=`
*Là khách không có app, tôi quét QR bằng camera và vẫn đọc được giới thiệu.*

- [ ] Trang HTML (vi, en, zh, ja, ko, fr) có tên, ảnh, thuyết minh theo ngôn ngữ (thiếu thì tiếng Việt → `Description`), toạ độ, bán kính, chọn ngôn ngữ, nút "Mở trong ứng dụng" (`foodguide://poi/{id}`) và "Tải ứng dụng FoodGuideApp" (`AppDownloadUrl`, rỗng thì `#`).
- [ ] Quán không tồn tại hoặc đã ẩn: trang 404 "Không tìm thấy địa điểm này".

#### F-42 Ảnh QR
- [ ] `GET /api/Qr/{id}` (landing), `/deep-link`, `/metadata`, `/settings`.

#### F-43 TTS server (Azure, tuỳ chọn)
- [ ] `GET /api/Audio/{poiId}/{lang}` trả MP3 tạo bằng Azure AI Speech, cache file theo hash text + giọng; không có key → 503.
- [ ] Chưa làm: app và landing page chưa phát audio này.

#### F-44 Analytics
- [ ] Nhận sự kiện ẩn danh, chuẩn hoá tên cũ/mới (`listen` → `poi_listen`, `location` → `location_update`...); bỏ tên lạ (400).
- [ ] Báo cáo: `summary`, `active-users`, `top-pois`, `avg-duration`, `heatmap`, `routes`, `trend`, `events`; `Usage` và `Monitoring` cho trang Giám sát.

#### F-45 Khởi tạo dữ liệu
- [ ] Khởi động: tự migrate DB; DB mới thì seed 7 quán Vĩnh Khánh + 6 ngôn ngữ + 1 tour; tạo tài khoản admin nếu có `SeedAdmin:Password`.

## 5. User flow chính

Sơ đồ chi tiết: [activity geofence](diagrams.md#3-activity-geofence--tự-thuyết-minh), [sequence app](diagrams.md#4-sequence-app-khách), [sequence QR](diagrams.md#5-sequence-quét-qr-và-deep-link).

**Flow 1: đi bộ và nghe tự động (flow chính)**

1. Mở app → Trang chủ: bản đồ + thẻ "POI gần nhất" (ĐANG CHỜ). App tải POI (hoặc cache).
2. Bấm "Bắt đầu theo dõi" → cấp quyền vị trí → tem LIVE, thẻ POI gần nhất cập nhật khoảng cách.
3. Tới gần quán (≤ bán kính + 50 m): "Bạn đang đến gần: ...".
4. Bước vào bán kính: thẻ **ĐANG THUYẾT MINH** + tên quán, điện thoại đọc thuyết minh.
5. Muốn ngắt: bấm "Dừng" trên thẻ. Đi tiếp sang quán khác: lặp lại bước 3–4.
6. Xong: bấm "Dừng theo dõi".

**Flow 2: quét QR ở quán**

- Trong app: Trang chủ → "Quét QR" → quét mã ở quán → popup kết quả → chi tiết quán → "Nghe lại".
- Camera thường: quét → mở landing `/p/{id}` trên trình duyệt → đọc chữ, đổi ngôn ngữ → "Mở trong ứng dụng" → app mở chi tiết quán.

**Flow 3: đi theo tour**

Tab Tour → chọn tour → xem danh sách điểm theo thứ tự → chạm một điểm → chi tiết quán → "Nghe lại". (Tự thuyết minh vẫn chạy ở Trang chủ nếu đang theo dõi.)

**Flow 4: đổi ngôn ngữ**

Tab Cài đặt → chọn ngôn ngữ → "Lưu cài đặt" → tên tab và chữ trên app đổi; lần thuyết minh kế tiếp đọc bằng ngôn ngữ mới (cần máy có giọng đọc cho ngôn ngữ đó).

**Flow 5: chủ quán cập nhật nội dung (WebAdmin)**

Đăng nhập → Nội dung thuyết minh → chọn quán → nhập tiếng Việt → Lưu (tự dịch) → Quản lý Audio → nghe thử → Mã QR → tải QR để in.

## 6. Yêu cầu phi chức năng

| Nhóm | Yêu cầu | Hiện trạng |
| --- | --- | --- |
| Hiệu năng | Vòng GPS ~4 s; phát hiện vào vùng trong ~2–6 s; gọi API POI timeout 12 s; ảnh POI ≤ 2 MB, có cache ảnh 3–7 ngày | Đã có |
| Mạng yếu / offline | Danh sách POI và thuyết minh chữ chạy từ cache; TTS chạy offline nếu máy có giọng | Đã có. Bản đồ, tour, QR, deep link **cần mạng** |
| Pin / GPS | Chỉ theo dõi khi khách bấm bắt đầu; dừng thì tắt hẳn; analytics vị trí tối đa 1 lần / 15 s | Đã có. Độ chính xác GPS luôn ở mức `Best` (tốn pin hơn) |
| Bảo mật | JWT + role + POI được gán, kiểm DB mỗi request; BCrypt; secret ngoài source; CORS allowlist; upload ảnh giới hạn loại và dung lượng | Đã có. App cho phép HTTP (cần cho test ngrok/LAN) |
| Riêng tư | Khách ẩn danh (GUID); heatmap làm tròn toạ độ | Đã có. Chưa có màn hình xin đồng ý/thông báo quyền riêng tư |
| Trợ năng | WCAG AA: tương phản chữ ≥ 4.5:1, vùng chạm ≥ 44 px (nút Dừng ≥ 48 dp), không chỉ dùng màu để báo trạng thái | Theo `DESIGN.md`; cần kiểm lại khi thiết kế Figma |
| Đa ngôn ngữ | App: 6 ngôn ngữ (UI + nội dung). WebAdmin: tiếng Việt. Landing: 6 ngôn ngữ | Đã có. Một số thông báo lỗi trong app (QR, quyền vị trí) chỉ có tiếng Việt |
| Nền tảng | Android (chính), iOS (IPA không ký qua GitHub Actions), Windows | iOS chưa theo dõi nền khi khoá màn hình |

## 7. Checklist test thực địa Vĩnh Khánh

Thiết bị: iPhone + 4G, API chạy trên laptop, mở ra ngoài bằng ngrok. Tick từng dòng, ghi lại số mét / giây nếu sai.

**Chuẩn bị (ở nhà)**

- [ ] `ngrok http 5000` chạy; đặt `PublicBaseUrl` = URL ngrok, restart API.
- [ ] Build IPA với `api_base_url` = URL ngrok, cài lên iPhone (eSign/Sideloadly).
- [ ] WebAdmin → Mã QR: in QR landing của 7 quán.
- [ ] iPhone: Cài đặt → Trợ năng → Nội dung được đọc → Giọng nói: tải giọng **Tiếng Việt** và **English** (và ngôn ngữ muốn thử).
- [ ] Laptop sạc đầy, không cho ngủ; iPhone tắt chế độ nguồn điện thấp.

**Tại chỗ**

- [ ] Mở app trên 4G: "Đã tải 7 POI" (không có chữ "(cache)").
- [ ] Bản đồ hiện đúng phố Vĩnh Khánh, 7 marker và vòng tròn.
- [ ] Bấm "Bắt đầu theo dõi" → cấp quyền "Khi dùng app" → tem LIVE, vị trí chấm xanh gần đúng chỗ đứng (lệch ≤ ~15 m).
- [ ] Đi từ đầu phố (Quán Ốc Vũ) tới cuối phố (Ớt Xiêm Quán). Với **mỗi quán** ghi: có báo "đang đến gần" không; tự đọc ở khoảng cách bao nhiêu mét; có đọc nhầm quán bên cạnh không.
- [ ] Đứng yên trong vùng 1 phút: **không** đọc lặp liên tục.
- [ ] Bấm "Dừng" khi đang đọc: tắt tiếng ngay, thẻ ĐANG THUYẾT MINH biến mất.
- [ ] Đổi sang English trong Cài đặt → quay lại quán: đọc tiếng Anh.
- [ ] Khoá màn hình 30 s khi đang theo dõi: ghi lại có còn đọc không (dự kiến **không** trên iOS).
- [ ] Có tiếng ồn/nhạc: âm lượng TTS có nghe rõ không.
- [ ] Quét QR in sẵn bằng **app**: mở đúng quán, "Nghe lại" đọc được.
- [ ] Quét QR bằng **camera iPhone**: mở landing qua ngrok; đổi ngôn ngữ; "Mở trong ứng dụng" mở app đúng quán.
- [ ] Bật chế độ máy bay → mở lại app: vẫn có danh sách POI "(cache)", bản đồ ra sao (ghi lại).
- [ ] Tab Tour: thấy tour Vĩnh Khánh, 7 điểm đúng thứ tự.
- [ ] Sau buổi test: WebAdmin → Thống kê/Giám sát thấy lượt mở app, quét QR, lượt nghe, heatmap đúng khu phố.
- [ ] Ghi lại: pin tụt bao nhiêu % sau ~30 phút theo dõi.

## 8. Màn hình app cho Figma

Theo `DESIGN.md`: giao diện sáng ấm (không dark mode), viền 2 px đậm, bóng cứng, tem trạng thái chữ mono in hoa, chữ Be Vietnam Pro, màu chính `#00704a`, nhấn `#c8431f`. Mọi chữ phải có bản dài nhất (tiếng Pháp) và chữ Trung/Nhật/Hàn. Thanh tab dưới: **Trang chủ · POI · Tour · Cài đặt**.

| # | Màn hình | Thành phần | Trạng thái cần vẽ |
| --- | --- | --- | --- |
| S1 | **Trang chủ / Bản đồ** | Bản đồ ≥ 55% chiều cao; chú thích (Bạn, Gần nhất); dòng trạng thái; tem LIVE; thẻ POI gần nhất (tên, khoảng cách, tem GẦN NHẤT/ĐANG CHỜ, nhãn geofence, nút "Xem POI gần nhất"); nút "Bắt đầu theo dõi", "Dừng theo dõi", "Quét QR" | Đang tải POI · tải từ cache (offline) · lỗi tải · chưa theo dõi · đang theo dõi (LIVE) · GPS chưa ổn định · đang đến gần · trong geofence · **đang thuyết minh** (thẻ ĐANG THUYẾT MINH + nút Dừng lớn) · quán không có nội dung · bản đồ không tải được |
| S2 | **Hỏi quyền** (vị trí, camera) | Giải thích ngắn vì sao cần; nút cho phép | Chưa hỏi · bị từ chối (hướng dẫn mở Cài đặt) — hiện chỉ có hộp thoại "Lỗi" |
| S3 | **Danh sách POI** | Tiêu đề, phụ đề; thẻ quán: ảnh, tên, mô tả 2–3 dòng, khoảng cách, nhãn ngôn ngữ | Loading · rỗng · lỗi/offline (cache) · không có ảnh · không rõ khoảng cách |
| S4 | **Chi tiết POI** | Ảnh lớn, tên, ngôn ngữ, khoảng cách, mục "Mô tả", mục "Audio thuyết minh" (trạng thái + "Nghe lại" + "Dừng") | Sẵn sàng · đang phát · đã phát xong · đã dừng · lỗi audio (không có giọng) · không có ảnh · không có mô tả |
| S5 | **Quét QR** (modal) | Khung camera, hướng dẫn, nút Đóng | Đang quét · QR không hợp lệ · không tải được quán · thành công (thay popup "Kết quả QR" hiện tại) |
| S6 | **Danh sách tour** | Thẻ tour: tên, mô tả, số điểm | Loading · rỗng · lỗi mạng |
| S7 | **Chi tiết tour** | Tên, mô tả, danh sách điểm đánh số 1..n | Bình thường · không tải được quán · (chưa làm: bản đồ lộ trình, điểm đã đi) |
| S8 | **Cài đặt** | Thẻ chọn ngôn ngữ (6 lựa chọn, có cờ/tên bản địa), ô + thanh trượt bán kính 5–100 m, gợi ý, nút "Lưu cài đặt", dòng trạng thái | Chưa đổi · đã lưu · số không hợp lệ · ngoài 5–100 m |
| S9 | **Thông báo Android** (foreground service) | Biểu tượng, tiêu đề "đang theo dõi vị trí" | Đang theo dõi |
| S10 | **Landing page web** `/p/{id}` (không phải app, nhưng cùng bộ nhận diện) | Thương hiệu, chọn ngôn ngữ, tên quán, ảnh, nội dung, toạ độ/bán kính, nút "Mở trong ứng dụng", "Tải ứng dụng" | Bình thường · không có ảnh · không có nội dung · 404 |

Gợi ý khi thiết kế (chưa làm trong code): màn hình chào/onboarding 1–2 bước giải thích "bật theo dõi để nghe tự động"; hiển thị rõ khi đang offline.

## 9. Rủi ro và câu hỏi mở

| # | Rủi ro / phát hiện từ code | Ảnh hưởng | Đề xuất |
| --- | --- | --- | --- |
| R-01 | Quán liền nhau cách tối thiểu ~55 m (theo toạ độ gần đúng); bán kính seed 25 m nên geofence không chồng, nhưng chỗ sát nhất chỉ hở ~5 m và GPS có thể lệch hơn thế. Bản đồ trong app vẫn vẽ vòng tối thiểu 80 m nên **nhìn** vẫn chồng. DB tạo trước đây giữ bán kính cũ cho đến khi chạy `tools/update-real-db` | Có thể đọc nhầm quán bên cạnh, hoặc không kích hoạt vì vùng nhỏ | Đo toạ độ và thử bán kính tại thực địa; sửa cách vẽ vòng trên bản đồ |
| R-02 | iOS chỉ có quyền "Khi dùng app", không có background location | Khoá màn hình là ngừng thuyết minh | Quyết định có cần chạy nền trên iOS không |
| R-03 | Bán kính trong Cài đặt chỉ dùng khi quán không có bán kính; API luôn trả bán kính | Khách chỉnh nhưng không thấy khác | Bỏ mục này hoặc cho nó ghi đè thật |
| R-04 | Popup "Kết quả QR: Mạnh/Yếu" là **giá trị ngẫu nhiên** | Khách khó hiểu, trông như lỗi | Bỏ popup |
| R-05 | Sự kiện `listen` khi tự thuyết minh luôn ghi 10 s, gửi **trước** khi phát | Thời gian nghe trung bình không đúng | Ghi thời gian thật sau khi phát |
| R-06 | `app_open` ghi 2 lần (bảng Usage + Analytics) và mỗi lần quay lại Trang chủ; Giám sát cộng cả hai bảng | Số lần mở app bị phóng đại | Chỉ ghi một nơi, một lần mỗi phiên |
| R-07 | Bản đồ cần internet (Leaflet CDN + tile OSM) | Mất 4G là bản đồ trống | Chấp nhận, hoặc đóng gói Leaflet trong app |
| R-08 | Phụ thuộc giọng TTS có sẵn trên máy | Máy không có giọng zh/ko/ja thì im lặng hoặc đọc sai giọng | Dùng audio server (F-43) làm dự phòng |
| R-09 | Tự dịch bằng Google Translate không chính thức (GTranslate) | Dịch sai tên món, có thể bị chặn | Cho sửa tay từng bản dịch (đã có) và rà lại 6 ngôn ngữ |
| R-10 | Trang Tổng quan WebAdmin chỉ có lối tắt, chưa có số liệu | Ít giá trị | Thêm vài chỉ số chính |

**Câu hỏi mở cho owner**

1. Có cần app **chạy nền trên iPhone** (khoá màn hình vẫn đọc) không? Việc này đổi quyền vị trí sang "Luôn luôn".
2. Bỏ popup "Kết quả QR: Mạnh/Yếu" được không?
3. Mục "Bán kính geofence" trong Cài đặt: bỏ đi, hay cho nó thật sự thay bán kính của quán?
4. Có muốn app phát **audio MP3 từ server** (giọng Azure, đồng đều mọi máy) thay vì TTS của máy? Cần key Azure.
5. Tour có cần **bản đồ lộ trình** và đánh dấu điểm đã đi trong lần thiết kế Figma này không?
