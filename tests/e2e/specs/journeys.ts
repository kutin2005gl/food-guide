import type { APIRequestContext, Page, TestInfo } from '@playwright/test';
import { capture, expect, seededPoi, seededTour } from './fixtures';

export async function createAndEditPoi(
  page: Page,
  name: string,
  show?: (step: 'poi-list' | 'poi-create' | 'poi-edit') => Promise<void>,
) {
  const map = page.getByRole('region', { name: 'Bản đồ các điểm tham quan' });
  await expect(map.locator('.leaflet-overlay-pane path.leaflet-interactive:visible').first()).toBeVisible();
  await expect(map.locator('.leaflet-tile-loaded').first()).toBeAttached();
  await show?.('poi-list');
  // The seeded POI has no province, so it sits at the end of the nationwide list: find it by search.
  const search = page.getByLabel('Tìm khắp cả nước');
  await search.fill(seededPoi);
  await expect(page.locator('.poi-row-name', { hasText: seededPoi }).first()).toBeVisible();
  await search.fill('');

  const updated = `${name} đã sửa`;
  await page.getByRole('button', { name: 'Thêm khu ẩm thực', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Thêm khu ẩm thực', exact: true })).toBeVisible();

  await page.getByLabel('Tên khu ẩm thực').fill(name);
  await page.getByLabel('Loại', { exact: true }).selectOption('pho_am_thuc');
  await page.getByLabel('Tỉnh/thành').selectOption('ho-chi-minh');
  await page.getByLabel('Mô tả ngắn').fill('Mô tả địa điểm kiểm thử');
  await page.getByLabel('Vĩ độ').fill('10.7598');
  await page.getByLabel('Kinh độ').fill('106.7049');
  await page.getByLabel('Bán kính kích hoạt (m)').fill('45');
  await show?.('poi-create');
  await page.getByRole('button', { name: 'Lưu khu' }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Đã thêm khu ẩm thực mới.' })).toBeVisible();
  await expect(page.locator('.poi-row-name', { hasText: name })).toBeVisible();

  await page.getByRole('button', { name: `Thao tác cho ${name}`, exact: true }).click();
  await page.getByRole('button', { name: `Sửa ${name}`, exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Cập nhật khu ẩm thực' })).toBeVisible();
  await expect(page.getByLabel('Tên khu ẩm thực')).toHaveValue(name);
  await page.getByLabel('Tên khu ẩm thực').fill(updated);
  await page.getByLabel('Bán kính kích hoạt (m)').fill('55');
  await show?.('poi-edit');
  await page.getByRole('button', { name: 'Lưu khu' }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Đã cập nhật POI.' })).toBeVisible();

  return updated;
}

type TourWrite = { method: string; status: number; body: string };

export async function createAndReorderTour(
  page: Page,
  request: APIRequestContext,
  name: string,
  show?: () => Promise<void>,
) {
  const writes = async (): Promise<TourWrite[]> => {
    const response = await request.get(`${process.env.E2E_PROXY_URL}/__e2e/tour-writes`);
    expect(response.ok()).toBe(true);
    return response.json();
  };

  const form = page.locator('.form-panel');
  const card = page.locator('.tour-card').filter({ has: page.getByRole('heading', { name, exact: true }) });
  const order = form.locator('.route-row strong');
  const description = 'Hai điểm kiểm thử';
  const stops: { name: string; poiId: number }[] = [];
  await expect(page.getByRole('heading', { name: seededTour })).toBeVisible();
  await form.getByLabel('Tên tour').fill(name);
  await form.getByLabel('Mô tả', { exact: true }).fill(description);
  for (const stopName of [seededPoi, 'Ốc Đào II']) {
    const checkbox = form.getByRole('checkbox', { name: stopName, exact: true });
    await checkbox.check();
    const id = await checkbox.getAttribute('id');
    expect(id).toMatch(/^tour-poi-[1-9]\d*$/);
    stops.push({ name: stopName, poiId: Number(id!.slice('tour-poi-'.length)) });
  }

  const save = async (method: 'POST' | 'PUT', button: string, confirmation: string, expected: typeof stops) => {
    const names = expected.map(stop => stop.name);
    await expect(order).toHaveText(names);
    await show?.();

    const before = (await writes()).length;
    await form.getByRole('button', { name: button, exact: true }).click();
    await expect.poll(async () => (await writes()).length, { timeout: 30_000 }).toBe(before + 1);
    const write = (await writes())[before];
    expect(write.method).toBe(method);
    expect(write.status).toBe(200);
    const body = JSON.parse(write.body);
    expect(body).toMatchObject({ name, description, isActive: true });
    expect(body.id).toBeGreaterThan(0);
    expect(body.pois).toEqual(expected.map((stop, index) => ({ ...stop, order: index + 1 })));
    await expect(page.getByRole('status').filter({ hasText: confirmation })).toBeVisible();
    await expect(card.locator('.tour-stop-name')).toHaveText(names);
    return body.id;
  };

  const createdId = await save('POST', 'Tạo tour', 'Đã tạo tour mới.', stops);
  await card.getByRole('button', { name: 'Sửa', exact: true }).click();
  await expect(form.getByRole('heading', { name: 'Sửa tour' })).toBeVisible();
  await form.locator('.route-row').filter({ hasText: stops[1].name }).getByRole('button', { name: 'Đưa lên' }).click();
  const updatedId = await save('PUT', 'Lưu tour', 'Đã cập nhật tour.', [stops[1], stops[0]]);
  expect(updatedId).toBe(createdId);
}

export async function checkRestoredPoiMap(page: Page, info: TestInfo, evidenceName: string) {
  const map = page.getByRole('region', { name: 'Bản đồ các điểm tham quan' });
  const shapes = '.leaflet-overlay-pane path.leaflet-interactive';
  await expect(map.locator(shapes).first()).toBeAttached();
  const marker = map.locator(shapes + ':visible').first();

  try {
    await marker.waitFor({ state: 'visible', timeout: 2000 });
  } catch {
    info.annotations.push({
      type: 'POI map',
      description: `No visible markers in ${evidenceName}; the map needs Căn giữa.`,
    });
    await capture(page, info, evidenceName);
    await page.getByRole('button', { name: 'Căn giữa', exact: true }).click();
  }
  await expect(marker).toBeVisible();
}
