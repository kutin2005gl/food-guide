# Roadmap: đưa Food Guide lên mức "CV-ready"

Audit ngày 2026-11-30, trên branch `ui-redesign`. Mỗi task ghi agent đề xuất (lead có thể đổi).

## Phase 0: Repo hygiene (làm trước, nhanh)
| # | Task | Agent |
|---|---|---|
| 0.1 | Commit phần UI đang dở trên `ui-redesign`, rồi chốt `main` là nhánh chính | Lead |
| 0.2 | Bỏ `ngrok.exe`, `FoodGuide.db*` khỏi git (`git rm --cached`) và thêm vào `.gitignore`. DB sẽ tạo lại từ migrations + seed data | Codex |
| 0.3 | Xoá trang template `Counter.razor`, `Weather.razor` | Codex |
| 0.4 | Bỏ URL hard-code: ngrok URL trong `appsettings.json`, `http://localhost:5000` trong `WebAdmin/Program.cs`, `ApiConfig.cs`/`AppConfig.cs` ở MAUI → chuyển sang config theo môi trường | Codex |

## Phase 1: Security (điểm yếu lớn nhất khi recruiter đọc code)
| # | Task | Agent |
|---|---|---|
| 1.1 | Thêm JWT authentication cho API, login trả token, WebAdmin gửi token | Codex |
| 1.2 | Phân quyền theo role: Admin toàn quyền; Staff chỉ sửa POI được gán. Public endpoint (landing page, list POI cho app) để anonymous | Codex |
| 1.3 | Không cho `register` tạo admin tự do; sửa seed admin (password lấy từ config/user-secrets) | Codex |
| 1.4 | CORS chỉ cho phép origin cấu hình sẵn | Codex |
| 1.5 | Nâng `SQLitePCLRaw.lib.e_sqlite3` lên bản đã vá | Codex |

## Phase 2: Chất lượng & bằng chứng kỹ thuật
| # | Task | Agent |
|---|---|---|
| 2.1 | Project test xUnit cho API (`WebApplicationFactory` + SQLite in-memory): auth, phân quyền, CRUD POI | Codex |
| 2.2 | GitHub Actions: build + test mỗi lần push/PR, có badge trong README | Codex |
| 2.3 | Sửa bug: mỗi lần quét QR ghi thêm 2 monitoring event | Codex |
| 2.4 | Audio queue phía server đang dùng placeholder: bỏ đi, hoặc nối TTS thật (cần owner quyết định) | Lead quyết |

## Phase 3: UI redesign (theo `PRODUCT.md`)
| # | Task | Agent |
|---|---|---|
| 3.1 | Hoàn thiện redesign dashboard Blazor, gồm cả trạng thái loading/empty/error và responsive trên điện thoại | agy |
| 3.2 | Redesign app MAUI theo cùng design language, sau khi dashboard được duyệt | agy |

## Phase 4: Showcase cho CV
| # | Task | Agent |
|---|---|---|
| 4.1 | README: screenshots/GIF, sơ đồ kiến trúc, "Key engineering decisions", badge CI | agy |
| 4.2 | `docker-compose` chạy API + Admin bằng một lệnh | Codex |
| 4.3 | Deploy demo public (ví dụ Azure App Service) + tài khoản demo read-only (cần owner đồng ý) | Lead + owner |

## Owner cần trả lời
- Đây là đồ án nhóm hay cá nhân? Bạn làm phần nào? (để viết CV cho trung thực)
- Có muốn deploy demo public không? Nếu có thì dùng Azure hay nơi khác?
- Giữ repo `kutin2005gl/ThuyetMinhAmThuc` cùng lịch sử commit, hay tạo repo mới sạch?
- Audio queue phía server: bỏ đi hay làm TTS thật?
