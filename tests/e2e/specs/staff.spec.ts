import { randomUUID } from 'node:crypto';
import { capture, expect, homeHeading, navigate, openLogin, openMainMenu, test, waitForPoiPageAfterLogin } from './fixtures';

test('Staff chỉ thấy chức năng được cấp quyền và sửa POI phụ trách @flow', async ({ page, request }, info) => {
  const api = process.env.E2E_PROXY_URL!;
  const adminLogin = await request.post(`${api}/api/Auth/login`, {
    data: { username: process.env.E2E_USERNAME, password: process.env.E2E_PASSWORD },
  });
  await expect(adminLogin).toBeOK();
  const { token } = await adminLogin.json();
  const headers = { Authorization: `Bearer ${token}` };
  const name = `Quầy kiểm thử Staff (${info.project.name})`;
  const createPoi = await request.post(`${api}/api/Poi`, {
    headers,
    data: { name, description: 'Quầy được gán cho Staff', latitude: 10.7598, longitude: 106.7049, radiusMeters: 45 },
  });
  await expect(createPoi).toBeOK();
  const { id: poiId } = await createPoi.json();
  const username = `e2e-staff-${randomUUID()}`;
  const password = randomUUID();
  await expect(await request.post(`${api}/api/Auth/register`, {
    headers,
    data: { username, password, fullName: 'Nhân viên kiểm thử', role: 'Staff', poiId },
  })).toBeOK();

  await openLogin(page);
  await page.getByLabel('Tài khoản', { exact: true }).fill(username);
  await page.getByLabel('Mật khẩu', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
  await waitForPoiPageAfterLogin(page);

  const nav = await openMainMenu(page);
  await expect(nav.getByRole('link')).toHaveText([
    'Tổng quan', 'Điểm đến', 'Nội dung thuyết minh', 'Quản lý Audio', 'Tour', 'Mã QR',
  ]);
  await nav.getByRole('link', { name: 'Tổng quan', exact: true }).click();
  await expect(page.getByRole('heading', { name: homeHeading })).toBeVisible();
  await expect(page.locator('main a')).toHaveCount(5);
  const blockedRoutes = ['languagesetting', 'users', 'analytics', 'monitoring', 'duyet-du-lieu'];
  for (const route of blockedRoutes) {
    await expect(page.locator(`a[href="${route}"]`)).toHaveCount(0);
  }
  await capture(page, info, `staff-dashboard-${info.project.name}`);

  for (const route of blockedRoutes) {
    // Navigate directly within the current circuit so the Staff session stays authenticated.
    await page.evaluate(path => {
      const link = document.createElement('a');
      link.href = path;
      document.body.append(link);
      link.click();
      link.remove();
    }, `/${route}`);
    await expect(page).toHaveURL(new RegExp(`/${route}$`));
    await expect(page.getByRole('alert')).toHaveText('Bạn không có quyền truy cập trang này.');
  }

  await navigate(page, 'Nội dung thuyết minh', '/translations');
  await expect(page.locator('.cb-row-name')).toHaveText([name]);
  await expect(page.locator('#content-detail-title')).toHaveText(name);
  await expect(page.getByRole('tablist', { name: 'Miền' })).toHaveCount(0);
  await navigate(page, 'Quản lý Audio', '/audio');
  await expect(page.locator('.cb-row-name')).toHaveText([name]);
  await expect(page.locator('#audio-detail-title')).toHaveText(name);
  await navigate(page, 'Mã QR', '/qr');
  await expect(page.locator('.qr-card h3')).toHaveText([name]);
  // Staff see only what API gives them: no region bar or nationwide search.
  await expect(page.getByRole('tablist', { name: 'Miền' })).toHaveCount(0);
  await expect(page.getByLabel('Tìm khắp cả nước')).toHaveCount(0);

  await navigate(page, 'Điểm đến', '/pois');
  await expect(page.locator('.poi-row-name')).toHaveText([name]);
  // Staff keep the simple single-POI view: no region bar, search, filters or "more" menu.
  await expect(page.getByRole('tablist', { name: 'Miền' })).toHaveCount(0);
  await expect(page.getByLabel('Tìm khắp cả nước')).toHaveCount(0);
  await expect(page.getByRole('group', { name: 'Lọc' })).toHaveCount(0);
  await expect(page.getByRole('button', { name: `Thao tác cho ${name}` })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Thêm khu ẩm thực', includeHidden: true })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Thêm quán', includeHidden: true })).toHaveCount(0);
  // Staff cannot see or change the parent, province or category.
  await page.getByRole('button', { name: `Sửa ${name}`, exact: true }).click();
  await expect(page.getByLabel('Thuộc khu')).toHaveCount(0);
  await expect(page.getByLabel('Tỉnh/thành')).toHaveCount(0);
  await expect(page.getByLabel('Loại', { exact: true })).toHaveCount(0);
  await page.getByRole('button', { name: 'Đóng biểu mẫu' }).click();
  await expect(page.locator('.poi-btn-danger')).toHaveCount(0);
  await page.getByRole('button', { name: `Sửa ${name}`, exact: true }).click();
  await page.getByLabel('Bán kính kích hoạt (m)').fill('55');
  await page.getByRole('button', { name: 'Lưu POI' }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Đã cập nhật POI.' })).toBeVisible();
  const saved = await request.get(`${api}/api/Poi/${poiId}`);
  await expect(saved).toBeOK();
  expect(await saved.json()).toMatchObject({ radiusMeters: 55 });
});
