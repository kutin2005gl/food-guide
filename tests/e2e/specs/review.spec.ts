import AxeBuilder from '@axe-core/playwright';
import { copyFile, mkdir } from 'node:fs/promises';
import { join } from 'node:path';
import { capture, expect, login, navigate, test } from './fixtures';
import { seedUnverifiedPois } from './review-seed';

const startsWith = (text: string) => new RegExp(`^${text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}`);

test('Admin duyệt một địa điểm đã chỉnh vị trí và loại địa điểm còn lại @flow', async ({ page, request }, info) => {
  const api = process.env.E2E_PROXY_URL!;
  // Retries and repeats reuse the same database, so give each attempt its own rows.
  const tag = `${info.project.name} ${info.repeatEachIndex}.${info.retry}`;
  const province = `Kiểm thử ${tag}`;
  const approved = `Phố ăn vặt duyệt (${tag})`;
  const rejected = `Chợ đêm loại (${tag})`;
  const sourceUrl = 'https://example.com/pho-an-vat?nguon=1';
  seedUnverifiedPois([
    {
      name: approved, province, latitude: 10.7601, longitude: 106.7052, address: '12 Vĩnh Khánh, Quận 4',
      openingHours: '17:00 - 23:00', sourceUrls: [sourceUrl], warnings: ['Giờ mở cửa chưa được xác nhận'],
    },
    { name: rejected, province, category: 'cho_dem', latitude: 10.7655, longitude: 106.7011 },
  ]);

  await login(page);
  await navigate(page, 'Duyệt dữ liệu', '/duyet-du-lieu');
  await expect(page.getByRole('heading', { name: 'Duyệt dữ liệu', exact: true })).toBeVisible();

  // Count per province, then filter down to this test's two POIs.
  await page.getByRole('button', { name: `${province} (2)` }).click();
  await expect(page.getByRole('button', { name: `${province} (2)` })).toHaveAttribute('aria-pressed', 'true');
  const list = page.locator('.review-list');
  await expect(list.getByRole('button')).toHaveCount(2);

  await list.getByRole('button', { name: startsWith(approved) }).click();
  const detail = page.locator('#review-detail').filter({ has: page.getByRole('heading', { name: approved, exact: true }) });
  await expect(detail).toBeVisible();
  await expect(detail.getByText('12 Vĩnh Khánh, Quận 4')).toBeVisible();
  await expect(detail.getByText('17:00 - 23:00')).toBeVisible();
  await expect(detail.getByRole('note')).toContainText('Giờ mở cửa chưa được xác nhận');
  const link = detail.getByRole('link', { name: /example\.com/ });
  await expect(link).toHaveAttribute('href', sourceUrl);
  await expect(link).toHaveAttribute('target', '_blank');
  await expect(link).toHaveAttribute('rel', 'noopener noreferrer');

  const map = detail.getByRole('region', { name: 'Bản đồ chỉnh vị trí địa điểm' });
  const pin = map.locator('.leaflet-marker-icon');
  await expect(pin).toBeVisible();
  await expect(map.locator('.leaflet-tile-loaded').first()).toBeAttached();
  await expect(detail.getByLabel('Vĩ độ')).toHaveValue('10.7601');

  // Drag the marker, then change the radius: both must reach the form fields.
  // Keep the map clear of the fixed bottom navigation on phones.
  await map.evaluate(el => el.scrollIntoView({ block: 'center' }));
  // Wait until the pin stops moving before dragging it.
  let previous = '';
  await expect.poll(async () => {
    const current = JSON.stringify(await pin.boundingBox());
    const settled = current === previous;
    previous = current;
    return settled;
  }, { intervals: [250] }).toBe(true);
  const box = (await pin.boundingBox())!;
  const x = box.x + box.width / 2;
  const y = box.y + box.height / 2;
  await page.mouse.move(x, y);
  await page.mouse.down();
  await page.mouse.move(x + 20, y + 20, { steps: 8 });
  await page.mouse.up();
  await expect(detail.getByLabel('Vĩ độ')).not.toHaveValue('10.7601');
  const movedLat = Number(await detail.getByLabel('Vĩ độ').inputValue());
  const movedLng = Number(await detail.getByLabel('Kinh độ').inputValue());
  await detail.getByLabel('Bán kính (m)').fill('95');
  await detail.getByLabel('Bán kính (m)').press('Tab');

  // Audit and screenshot with the corrected position showing. A full-page screenshot resizes the
  // viewport, so it comes after the marker has been dragged.
  const axe = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa']).analyze();
  expect.soft(axe.violations.map(({ id, nodes }) => ({ id, targets: nodes.map(n => n.target) })),
    'Vi phạm WCAG 2.0 A/AA (axe)').toEqual([]);
  const size = await page.evaluate(() => ({
    clientWidth: document.documentElement.clientWidth, scrollWidth: document.documentElement.scrollWidth,
  }));
  expect.soft(size.scrollWidth, 'Tràn ngang').toBeLessThanOrEqual(size.clientWidth);
  await capture(page, info, 'duyet-du-lieu');
  const evidence = process.env.E2E_EVIDENCE_DIR;
  if (evidence) {
    await mkdir(evidence, { recursive: true });
    await copyFile(info.outputPath('duyet-du-lieu.png'), join(evidence, `duyet-du-lieu-${info.project.name}.png`));
  }

  // Confirmation can be cancelled without changing anything.
  await detail.getByRole('button', { name: `Duyệt ${approved}` }).click();
  await expect(detail.getByRole('group')).toContainText('Vị trí và bán kính đã chỉnh sẽ được lưu');
  await detail.getByRole('button', { name: 'Hủy' }).click();
  await expect(detail.getByRole('button', { name: `Duyệt ${approved}` })).toBeVisible();

  await detail.getByRole('button', { name: `Duyệt ${approved}` }).click();
  const confirm = detail.getByRole('button', { name: 'Xác nhận duyệt' });
  await expect(confirm).toBeFocused();
  await confirm.press('Enter');
  await expect(page.getByRole('status').filter({ hasText: `Đã duyệt “${approved}”` })).toBeVisible();
  await expect(page.getByRole('button', { name: startsWith(approved) })).toHaveCount(0);

  const publicList = await (await request.get(`${api}/api/Poi`)).json();
  const published = publicList.find((poi: { name: string }) => poi.name === approved);
  expect(published).toBeTruthy();
  expect(published.radiusMeters).toBe(95);
  expect(published.latitude).toBeCloseTo(movedLat, 5);
  expect(published.longitude).toBeCloseTo(movedLng, 5);

  // The other one is rejected and stays hidden from visitors.
  await expect(page.getByRole('heading', { name: rejected, exact: true })).toBeVisible();
  await page.getByRole('button', { name: `Loại ${rejected}` }).click();
  await page.getByRole('button', { name: 'Xác nhận loại' }).click();
  await expect(page.getByRole('status').filter({ hasText: `Đã loại “${rejected}”` })).toBeVisible();
  const afterReject = await (await request.get(`${api}/api/Poi`)).json();
  expect(afterReject.map((poi: { name: string }) => poi.name)).not.toContain(rejected);

  // It now shows under "Đã loại" without approve/reject buttons.
  await page.getByLabel('Trạng thái').selectOption('rejected');
  await page.getByRole('button', { name: startsWith(rejected) }).click();
  await expect(page.getByRole('heading', { name: rejected, exact: true })).toBeVisible();
  await expect(page.getByRole('button', { name: `Duyệt ${rejected}` })).toHaveCount(0);
  await expect(page.getByRole('note').filter({ hasText: 'chỉ xem được' })).toBeVisible();
});
