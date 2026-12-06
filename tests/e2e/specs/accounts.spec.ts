import { randomUUID } from 'node:crypto';
import type { Page } from '@playwright/test';
import { capture, expect, login, navigate, openLogin, openMainMenu, test, waitForPoiPageAfterLogin } from './fixtures';
import { seedPois } from './review-seed';

// In-circuit navigation keeps the Blazor session; a full page.goto would drop it.
const follow = (page: Page, href: string) => page.evaluate(path => {
  const link = document.createElement('a');
  link.href = path;
  document.body.append(link);
  link.click();
  link.remove();
}, href);

async function logout(page: Page) {
  const nav = await openMainMenu(page);
  await nav.getByRole('button', { name: 'Đăng xuất' }).click();
  await expect(page).toHaveURL(/\/login$/);
}

async function loginAs(page: Page, username: string, password: string) {
  await openLogin(page);
  await page.getByLabel('Tài khoản', { exact: true }).fill(username);
  await page.getByLabel('Mật khẩu', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
  await waitForPoiPageAfterLogin(page);
}

test('Tài khoản theo khu: Staff cả khu sửa quán, Staff một quán chỉ thấy quán của mình @flow', async ({ page, request }, info) => {
  const tag = `${info.project.name} ${info.repeatEachIndex}.${info.retry}`;
  const area = `Phố ăn vặt Sa Pa ${tag}`;
  const shopA = `Quán cá hồi ${tag}`;
  const shopB = `Quán thắng cố ${tag}`;
  seedPois([
    { name: area, province: 'Lào Cai', category: 'pho_am_thuc', latitude: 22.3364, longitude: 103.8438, verified: true },
    { name: shopA, province: 'Lào Cai', parent: area, latitude: 22.3366, longitude: 103.8440, verified: true },
    { name: shopB, province: 'Lào Cai', parent: area, latitude: 22.3362, longitude: 103.8436, verified: true },
  ]);
  const areaUser = `e2e-khu-${randomUUID()}`;
  const shopUser = `e2e-quan-${randomUUID()}`;
  const areaPassword = randomUUID();
  const shopPassword = randomUUID();

  await login(page);
  await navigate(page, 'Tài khoản', '/users');
  await follow(page, '/users?mien=bac&tinh=lao-cai');
  await expect(page.getByRole('group', { name: 'Cách xem' }).getByRole('button', { name: 'Theo khu' })).toHaveAttribute('aria-pressed', 'true');

  // Pick the seeded area: it has nobody yet.
  await page.locator('.area-pick').filter({ hasText: area }).click();
  const panel = page.getByRole('region', { name: area, exact: true });
  await expect(panel.getByText('Chưa có ai phụ trách.')).toBeVisible();
  await capture(page, info, 'accounts-empty-area');

  // Create a Staff for the whole area.
  await panel.getByLabel('Họ và tên').fill('Ban quản lý khu');
  await panel.getByLabel('Tên đăng nhập').fill(areaUser);
  await panel.getByLabel('Mật khẩu tạm').fill(areaPassword);
  await panel.getByRole('button', { name: 'Tạo và giao khu' }).click();
  await expect(page.getByRole('status').filter({ hasText: `Đã tạo tài khoản ${areaUser}` })).toBeVisible();
  await expect(panel.locator('.staff-item').filter({ hasText: areaUser }).getByText('Cả khu', { exact: true })).toBeVisible();

  // Create a Staff for one shop only.
  const create = panel.locator('.detail-block').filter({ hasText: 'Tạo tài khoản Staff mới cho khu này' });
  await create.getByLabel('Họ và tên').fill('Chủ quán thắng cố');
  await create.getByLabel('Tên đăng nhập').fill(shopUser);
  await create.getByLabel('Mật khẩu tạm').fill(shopPassword);
  await create.getByRole('radio', { name: 'Một quán' }).click();
  await create.getByLabel('Quán', { exact: true }).selectOption({ label: shopB });
  await create.getByRole('button', { name: 'Tạo và giao khu' }).click();
  await expect(page.getByRole('status').filter({ hasText: `Đã tạo tài khoản ${shopUser}` })).toBeVisible();
  const shopItem = panel.locator('.staff-item').filter({ hasText: shopUser });
  await expect(shopItem.getByText(`Một quán · ${shopB}`, { exact: true })).toBeVisible();
  await expect(panel.locator('.staff-item')).toHaveCount(2);
  await capture(page, info, 'accounts-by-area');

  // The same people appear in the "Theo người" table with their scope.
  await page.getByRole('group', { name: 'Cách xem' }).getByRole('button', { name: 'Theo người' }).click();
  const row = page.getByRole('row').filter({ hasText: shopUser });
  await expect(row.getByText(`Một quán · ${shopB}`, { exact: true })).toBeVisible();
  await expect(page.getByRole('row').filter({ hasText: areaUser }).getByText('Cả khu', { exact: true })).toBeVisible();
  await expect(page).toHaveURL(/xem=nguoi/);
  await capture(page, info, 'accounts-by-person');

  // Staff for the whole area sees the area and both shops, and can edit a shop.
  await logout(page);
  await loginAs(page, areaUser, areaPassword);
  const names = page.locator('.poi-row-name');
  await expect(names).toHaveText([area, shopA, shopB]);
  await expect(page.getByRole('tablist', { name: 'Miền' })).toHaveCount(0);
  await expect(page.getByLabel('Tìm khắp cả nước')).toHaveCount(0);
  await capture(page, info, 'accounts-staff-area-view');
  await page.locator('.poi-row').filter({ has: page.locator('.poi-row-name', { hasText: shopA }) }).locator('.poi-row-main').click();
  await page.getByRole('button', { name: `Sửa ${shopA}`, exact: true }).click();
  const description = `Món cá hồi nướng, sửa lúc ${randomUUID().slice(0, 8)}`;
  await page.getByLabel('Mô tả ngắn').fill(description);
  await page.getByRole('button', { name: 'Lưu POI' }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Đã cập nhật POI.' })).toBeVisible();

  const api = process.env.E2E_PROXY_URL!;
  const adminLogin = await request.post(`${api}/api/Auth/login`, {
    data: { username: process.env.E2E_USERNAME, password: process.env.E2E_PASSWORD },
  });
  await expect(adminLogin).toBeOK();
  const { token } = await adminLogin.json();
  const all = await request.get(`${api}/api/Poi`, { headers: { Authorization: `Bearer ${token}` } });
  const saved = (await all.json()).find((p: { name: string }) => p.name === shopA);
  expect(saved.description).toBe(description);

  // Staff for one shop sees only that shop.
  await logout(page);
  await loginAs(page, shopUser, shopPassword);
  await expect(names).toHaveText([shopB]);
  await expect(page.getByRole('button', { name: `Sửa ${shopB}`, exact: true })).toBeVisible();
  await capture(page, info, 'accounts-staff-shop-view');
});
