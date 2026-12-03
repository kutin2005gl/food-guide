# 22: Bỏ dark mode WebAdmin, chỉ giao diện sáng (Lead)

- **Goal:** owner chốt 2026-12-03: chỉ dùng light, bỏ nút chuyển sáng/tối.
- **Scope:** `WebAdmin/Components/App.razor`, `WebAdmin/Components/Layout/NavMenu.razor(.css)`, `WebAdmin/wwwroot/app.css`, `DESIGN.md`, `.lead/STATUS.md`.
- **Việc:** xoá nút toggle trong NavMenu + CSS của nó; xoá script localStorage/prefers-color-scheme + `fgToggleTheme` trong App.razor, cố định `data-theme="light" data-bs-theme="light"`; xoá mọi khối `[data-theme="dark"]` trong app.css, đặt `color-scheme: light`. DESIGN.md: bỏ cột Dark, bỏ phần toggle.
- **Acceptance:** `dotnet build WebAdmin` 0 error; grep `data-theme="dark"`/`fgToggleTheme` trong WebAdmin (trừ lib/) = 0; CI xanh.
