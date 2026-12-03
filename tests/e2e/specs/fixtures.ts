import { test as base, expect, type Locator, type Page, type TestInfo } from '@playwright/test';
import { fileURLToPath } from 'node:url';

const transparentTile = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jC1sAAAAASUVORK5CYII=',
  'base64',
);

export const test = base.extend({
  page: async ({ context, page }, use) => {
    await context.route(/https:\/\/([a-z]+\.)?tile\.openstreetmap\.org\//, route =>
      route.fulfill({ body: transparentTile, contentType: 'image/png' }));
    // Use the same pinned JS, CSS, markers and fonts as WebAdmin, even offline.
    await context.route('https://unpkg.com/leaflet@1.9.4/dist/**', route => {
      const url = new URL(route.request().url());
      const asset = url.pathname.split('/').at(-1);
      const folder = url.pathname.includes('/images/') ? 'images/' : '';
      const path = fileURLToPath(new URL(`../node_modules/leaflet/dist/${folder}${asset}`, import.meta.url));
      return route.fulfill({ path });
    });
    await context.route('https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.1/font/**', route => {
      const url = new URL(route.request().url());
      const asset = url.pathname.split('/').at(-1);
      const folder = url.pathname.includes('/fonts/') ? 'fonts/' : '';
      const path = fileURLToPath(new URL(`../node_modules/bootstrap-icons/font/${folder}${asset}`, import.meta.url));
      return route.fulfill({ path });
    });
    await use(page);
  },
});

export { expect };
export const seededPoi = 'Quán Ốc Vũ';
export const seededTour = /Food Tour Vĩnh Khánh/;
export const homeHeading = 'Tổng quan quản trị thuyết minh ẩm thực';
export const poiHeading = 'Điểm tham quan';

export async function openLogin(page: Page) {
  await page.goto('/login');
  await expect(page.getByRole('heading', { name: 'Đăng nhập Admin' })).toBeVisible();
}

export async function login(page: Page) {
  await openLogin(page);
  await page.getByLabel('Tài khoản', { exact: true }).fill(process.env.E2E_USERNAME!);
  await page.getByLabel('Mật khẩu', { exact: true }).fill(process.env.E2E_PASSWORD!);
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
  await expect(page).toHaveURL(/\/pois$/);
  await expect(page.getByRole('heading', { name: poiHeading, exact: true })).toBeVisible();
}

export async function openMainMenu(page: Page): Promise<Locator> {
  const nav = page.getByRole('navigation', { name: 'Menu chính' });
  if (!(await nav.isVisible())) {
    await page.getByRole('checkbox', { name: 'Mở menu' }).check();
  }
  await expect(nav).toBeVisible();
  return nav;
}

export async function navigate(page: Page, name: string, path: string) {
  const quickLink = page.getByRole('navigation', { name: 'Điều hướng nhanh' })
    .getByRole('link', { name, exact: true });
  if (await quickLink.isVisible()) {
    await quickLink.tap();
  } else {
    const nav = await openMainMenu(page);
    await nav.getByRole('link', { name, exact: true }).click();
  }
  await expect(page).toHaveURL(new RegExp(`${path}$`));
}

export async function capture(page: Page, info: TestInfo, name: string) {
  const path = info.outputPath(`${name}.png`);
  await page.screenshot({ path, fullPage: true, animations: 'disabled' });
  await info.attach(name, { path, contentType: 'image/png' });
}
