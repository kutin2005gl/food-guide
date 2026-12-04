# Report: 20-u4-stats-monitor-users
- File đổi: `WebAdmin/Components/Pages/Home.razor` (+`.css`), `Analytics.razor` (+`.css`), `Monitoring.razor` (+`.css`), `Users.razor`, `LanguageSettings.razor`, `Login.razor`.
- Đã làm: áp dụng hybrid A+C (`--fg-*` tokens, `.fg-card`, `.fg-btn`, `.fg-btn-primary`, `.fg-stamp`, `.fg-mono`), tem `LIVE` ở `/monitoring`, thẻ số liệu mono lớn ở `/analytics` và `/monitoring`, biểu đồ theo token màu, trạng thái skeleton/empty/error ("Thử lại"), responsive 375px–1280px.
- Điểm chưa làm: chưa chạy `dotnet build WebAdmin` và chưa kiểm thử trình duyệt thực tế (theo rule không chạy lệnh shell).
- Lưu ý cho lead: giữ nguyên route, logic API, và toàn bộ chữ giao diện tiếng Việt; không đụng file layout/css chung.
