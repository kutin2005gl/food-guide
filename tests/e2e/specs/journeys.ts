import type { APIRequestContext, Locator, Page, TestInfo } from '@playwright/test';
import { capture, expect, seededPoi } from './fixtures';
import { seedPois } from './review-seed';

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

  const seed = tourSeed(name);
  const editor = page.getByRole('region', { name });
  const newEditor = page.getByRole('region', { name: 'Tạo tour mới' });
  const card = page.locator('.tour-card').filter({ has: page.getByRole('heading', { name, exact: true }) });
  const description = 'Ba điểm kiểm thử';
  await expect(page.getByRole('heading', { name: 'Tour', exact: true, level: 1 })).toBeVisible();

  // A tour belongs to one province: pick it first, then create.
  const tabs = page.getByRole('tablist', { name: 'Miền' });
  await tabs.getByRole('tab', { name: /^Miền Bắc/ }).click();
  await page.getByRole('tabpanel').getByRole('button', { name: /^Lạng Sơn/ }).click();
  await page.getByRole('button', { name: 'Tạo tour', exact: true }).click();
  await expect(newEditor).toBeVisible();
  await expect(newEditor.getByText('Miền Bắc › Lạng Sơn')).toBeVisible();
  await newEditor.getByLabel('Tên tour').fill(name);
  await newEditor.getByLabel('Mô tả', { exact: true }).fill(description);

  // The picker only offers stops of that province.
  await expect(newEditor.getByRole('group', { name: 'Chọn điểm để thêm vào tour' })).toContainText('Chỉ hiện điểm ở Lạng Sơn');
  await expect(newEditor.getByRole('checkbox', { name: seed.otherProvince, exact: true })).toHaveCount(0);
  const stops: { name: string; poiId: number }[] = [];
  for (const stopName of seed.shops) {
    const checkbox = newEditor.getByRole('checkbox', { name: stopName, exact: true });
    await checkbox.check();
    const id = await checkbox.getAttribute('id');
    expect(id).toMatch(/^tour-poi-[1-9]\d*$/);
    stops.push({ name: stopName, poiId: Number(id!.slice('tour-poi-'.length)) });
  }

  const order = (scope: Locator) => scope.locator('.tour-stop-name');
  await expect(order(newEditor)).toHaveText(seed.shops);
  // The walking estimate follows the order of the stops (haversine between consecutive stops).
  await expect(page.getByRole('region', { name: 'Lộ trình trên bản đồ' })).toContainText(/Lạng Sơn · khoảng \d+(,\d)? (m|km) đi bộ/);

  // Keyboard: focus the "up" button of the last stop and press Enter; focus must stay on that stop's controls.
  const lastUp = newEditor.getByRole('button', { name: `Đưa ${stops[2].name} lên`, exact: true });
  await lastUp.focus();
  await page.keyboard.press('Enter');
  await expect(order(newEditor)).toHaveText([stops[0].name, stops[2].name, stops[1].name]);
  await expect(lastUp).toBeFocused();

  const save = async (scope: Locator, method: 'POST' | 'PUT', confirmation: string, expected: typeof stops) => {
    const names = expected.map(stop => stop.name);
    await expect(order(scope)).toHaveText(names);
    await show?.();

    const before = (await writes()).length;
    await scope.getByRole('button', { name: 'Lưu tour', exact: true }).click();
    await expect.poll(async () => (await writes()).length, { timeout: 30_000 }).toBe(before + 1);
    const write = (await writes())[before];
    expect(write.method).toBe(method);
    expect(write.status).toBe(200);
    const body = JSON.parse(write.body);
    expect(body).toMatchObject({ name, description, isActive: true });
    expect(body.id).toBeGreaterThan(0);
    expect(body.pois).toEqual(expected.map((stop, index) => ({ ...stop, order: index + 1 })));
    await expect(page.getByRole('status').filter({ hasText: confirmation })).toBeVisible();
    await expect(card.getByText('3 điểm dừng')).toBeVisible();
    return body.id;
  };

  const createdId = await save(newEditor, 'POST', 'Đã tạo tour mới.', [stops[0], stops[2], stops[1]]);
  // After saving, the editor stays open on the saved tour, which is now live in the app.
  await expect(editor).toBeVisible();
  await expect(editor.getByText('Đang hiện trên app')).toBeVisible();
  await editor.getByRole('button', { name: `Đưa ${stops[1].name} lên`, exact: true }).click();
  const updatedId = await save(editor, 'PUT', 'Đã cập nhật tour.', [stops[0], stops[1], stops[2]]);
  expect(updatedId).toBe(createdId);
}

// Seeds a province-local tour kit straight into the throwaway database: an area, three shops of it, and one
// stop of another province that must never be offered. Names carry the tour name, so every attempt is unique.
export function tourSeed(tourName: string) {
  return {
    area: `Khu ẩm thực ${tourName}`,
    shops: ['Quán A', 'Quán B', 'Quán C'].map(shop => `${shop} · ${tourName}`),
    otherProvince: `Điểm Sơn La · ${tourName}`,
  };
}

export function seedTourPois(tourName: string) {
  const seed = tourSeed(tourName);
  seedPois([
    { name: seed.area, province: 'Tỉnh Lạng Sơn', category: 'pho_am_thuc', latitude: 21.8537, longitude: 106.7615, verified: true },
    ...seed.shops.map((shop, i) => ({
      name: shop, province: 'Tỉnh Lạng Sơn', latitude: 21.8537 + i * 0.002, longitude: 106.7615 + i * 0.001,
      verified: true, parent: seed.area,
    })),
    { name: seed.otherProvince, province: 'Tỉnh Sơn La', category: 'cho', latitude: 21.3256, longitude: 103.9188, verified: true },
  ]);
  return seed;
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
