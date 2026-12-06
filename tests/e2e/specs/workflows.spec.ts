import type { Locator, TestInfo } from '@playwright/test';
import { capture, expect, login, navigate, openLogin, openMainMenu, seededPoi, test, waitForPoiPageAfterLogin } from './fixtures';
import { checkRestoredPoiMap, createAndEditPoi, createAndReorderTour, seedTourPois } from './journeys';

test('Đăng nhập bằng bàn phím và đăng xuất @flow', async ({ page }) => {
  await openLogin(page);
  const username = page.getByLabel('Tài khoản', { exact: true });
  const password = page.getByLabel('Mật khẩu', { exact: true });
  const submit = page.getByRole('button', { name: 'Đăng nhập', exact: true });

  for (let tab = 0; tab < 10; tab++) {
    await page.keyboard.press('Tab');
    if (await username.evaluate(element => element === document.activeElement)) break;
  }

  await expectKeyboardFocus(username);
  await page.keyboard.type(process.env.E2E_USERNAME!);
  await page.keyboard.press('Tab');
  await expectKeyboardFocus(password);
  await page.keyboard.type(process.env.E2E_PASSWORD!);
  await page.keyboard.press('Tab');
  await expectKeyboardFocus(submit);
  await page.keyboard.press('Enter');
  await waitForPoiPageAfterLogin(page);

  const nav = await openMainMenu(page);
  await expect(nav.getByText('Quản trị viên')).toBeVisible();
  await nav.getByRole('button', { name: 'Đăng xuất' }).click();
  await expect(page).toHaveURL(/\/login$/);
  await expect(page.getByRole('heading', { name: 'Đăng nhập Admin' })).toBeVisible();

  await page.goto('/users');
  await expect(page).toHaveURL(/\/login$/);
  await expect(page.getByRole('heading', { name: 'Đăng nhập Admin' })).toBeVisible();
});

async function expectKeyboardFocus(control: Locator) {
  await expect(control).toBeFocused();
  expect(await control.evaluate(element => {
    const css = getComputedStyle(element);
    const outline = css.outlineStyle !== 'none' && parseFloat(css.outlineWidth) > 0;
    return element.matches(':focus-visible') && (outline || css.boxShadow !== 'none');
  })).toBe(true);
}

function workflowName(prefix: string, info: TestInfo) {
  // A previous attempt may already have written to the shared database.
  // --repeat-each runs the same test again on the same database, so the repeat index is part of the name too.
  const name = info.repeatEachIndex ? `${prefix} ${info.project.name} ${info.repeatEachIndex}` : `${prefix} ${info.project.name}`;
  return info.retry ? `${name} (${info.retry + 1})` : name;
}

test('Điểm đến: bản đồ, danh sách, thêm và sửa POI @flow', async ({ page }, info) => {
  await login(page);
  const updated = await createAndEditPoi(page, workflowName('Điểm kiểm thử', info), async step => {
    if (step !== 'poi-list') await capture(page, info, step);
  });
  await navigate(page, 'Tổng quan', '/');
  await navigate(page, 'Điểm đến', '/pois');
  await checkRestoredPoiMap(page, info, 'poi-map-after-return');
  // Region lists are paged, so find the edited POI by searching the whole country.
  await page.getByLabel('Tìm khắp cả nước').fill(updated);
  const row = page.locator('.poi-row').filter({ has: page.locator('.poi-row-name', { hasText: updated }) });
  await row.locator('.poi-row-main').click();
  await expect(row).toContainText('Bán kính 55 m');
});

test('Điểm đến: tải, dữ liệu rỗng, lỗi 503 và thử lại @flow', async ({ page, request }, info) => {
  const setMode = async (mode: string) => {
    const response = await request.put(`${process.env.E2E_PROXY_URL}/__e2e/pois`, { params: { mode } });
    expect(response.status()).toBe(204);
  };
  await login(page);

  try {
    await navigate(page, 'Tổng quan', '/');
    await setMode('loading');
    await navigate(page, 'Điểm đến', '/pois');
    await expect(page.getByRole('region', { name: 'Đang tải danh sách POI' })).toBeVisible();
    await capture(page, info, 'poi-loading');

    await setMode('empty');
    await expect(page.getByRole('heading', { name: 'Chưa có POI nào' })).toBeVisible();
    await capture(page, info, 'poi-empty');

    await navigate(page, 'Tổng quan', '/');
    await setMode('error');
    await navigate(page, 'Điểm đến', '/pois');
    const alert = page.getByRole('alert').filter({ hasText: 'Không tải được danh sách POI' });
    await expect(alert).toBeVisible();
    await capture(page, info, 'poi-api-error');

    await setMode('live');
    await alert.getByRole('button', { name: 'Thử lại' }).click();
    await expect(alert).toHaveCount(0);
    await expect(page.locator('.poi-row').first()).toBeVisible();
    await checkRestoredPoiMap(page, info, 'poi-map-after-retry');
  } finally {
    await setMode('live');
  }
});

test('Tour: tạo tour 3 điểm cùng tỉnh, đổi thứ tự và lưu @flow', async ({ page, request }, info) => {
  const name = workflowName('Tour kiểm thử', info);
  seedTourPois(name);
  await login(page);
  await navigate(page, 'Tour', '/tours');
  await createAndReorderTour(page, request, name);
});
