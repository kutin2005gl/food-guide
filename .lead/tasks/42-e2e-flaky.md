# 42 — Playwright e2e hay flaky khi máy tải nặng

Model: gpt-6.2-sol, effort medium.

## Goal
Suite tests/e2e flaky trên project phone khi máy tải nặng (login/heading chậm). Giảm flaky bằng cách chờ đúng điều kiện và cấu hình retry/timeout hợp lý (vd retries chỉ khi CI hoặc 1 lần, expect timeout), KHÔNG che lỗi thật, không dùng waitForTimeout thêm.

## Scope
Chỉ tests/e2e/. Không sửa app/WebAPI/WebAdmin. Không đụng API 5200, dashboard 5210, ngrok, DB thật. Không commit.

## Acceptance
Cấu hình/spec parse được (`npx playwright test --list`). Chạy được suite thì ghi kết quả; sandbox chặn thì ghi rõ lệnh + lỗi, đừng cố vòng.

## Report
Đã đổi gì, vì sao, lệnh + kết quả, việc chưa kiểm.
