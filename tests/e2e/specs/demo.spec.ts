import { fileURLToPath } from 'node:url';
import { setTimeout as delay } from 'node:timers/promises';
import { expect, homeHeading, login, navigate, openMainMenu, seededPoi, stubMapAssets, test } from './fixtures';
import { checkRestoredPoiMap, createAndEditPoi, createAndReorderTour, seedTourPois } from './journeys';

test('Video tổng hợp quản trị @demo', async ({ browser, baseURL, viewport, request }, info) => {
  test.setTimeout(120_000);
  const context = await browser.newContext({
    baseURL,
    viewport,
    colorScheme: 'light',
    recordVideo: { dir: info.outputPath('recording'), size: { width: 1280, height: 800 } },
  });
  const page = await context.newPage();
  const video = page.video()!;
  const pause = () => delay(1000);
  seedTourPois('Tour demo');

  try {
    await stubMapAssets(context);
    await login(page, pause);
    await navigate(page, 'Tổng quan', '/');
    await expect(page.getByRole('heading', { name: homeHeading })).toBeVisible();
    await pause();

    await navigate(page, 'Điểm đến', '/pois');
    await checkRestoredPoiMap(page, info, 'poi-map-demo');
    await createAndEditPoi(page, 'Điểm đến demo', pause);
    await pause();

    await navigate(page, 'Tour', '/tours');
    await expect(page.getByRole('heading', { name: 'Tour', exact: true, level: 1 })).toBeVisible();
    await createAndReorderTour(page, request, 'Tour demo', pause);
    await pause();

    await navigate(page, 'Mã QR', '/qr');
    await page.getByLabel('Tìm khắp cả nước').fill(seededPoi);
    const qr = page.getByRole('img', { name: `QR ${seededPoi}`, exact: true });
    await expect(qr).toBeVisible();
    await expect.poll(() => qr.evaluate(img => (img as HTMLImageElement).naturalWidth)).toBeGreaterThan(0);
    await pause();

    await navigate(page, 'Thống kê', '/analytics');
    await expect(page.getByRole('region', { name: 'Tổng quan số liệu' })).toBeVisible();
    await pause();

    await navigate(page, 'Giám sát', '/monitoring');
    await expect(page.getByRole('status', { name: 'Tổng trạng thái' })).toBeVisible();
    await pause();

    await navigate(page, 'Tài khoản', '/users');
    await expect(page.getByRole('region', { name: 'Tổng quan tài khoản' })).toBeVisible();
    await pause();

    const nav = await openMainMenu(page);
    await nav.getByRole('button', { name: 'Đăng xuất' }).click();
    await expect(page).toHaveURL(/\/login$/);
    await expect(page.getByRole('heading', { name: 'Đăng nhập Admin' })).toBeVisible();
    await expect(page.locator('.sidebar, .bottom-nav')).toHaveCount(0);
    await pause();
  } finally {
    await context.close();
  }

  await video.saveAs(fileURLToPath(new URL('../../../.lead/evidence/t1/TONG-HOP.webm', import.meta.url)));
  await video.delete();
});
