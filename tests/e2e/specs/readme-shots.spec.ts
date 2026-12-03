import { fileURLToPath } from 'node:url';
import { expect, login, test } from './fixtures';

// Regenerates the README screenshots: `npm test -- --grep @readme`.
const folder = new URL('../../../docs/images/screenshots/', import.meta.url);
// The Vĩnh Khánh food stalls seeded by the WebAPI.
const seededPoiCount = 7;

test('Ảnh README trang Điểm đến @readme', async ({ page }, info) => {
  // README shows the real base map: let OpenStreetMap tiles through (needs network).
  await page.context().unroute(/https:\/\/([a-z]+\.)?(tile\.openstreetmap\.org|tile\.openstreetmap\.de)\//);
  await login(page);

  // Other specs add POIs to the shared database. Shoot only the seeded data,
  // so a full run never rewrites the committed images with test POIs.
  const count = page.getByText(/^\d+ \/ \d+ POI$/);
  await expect(count).toBeVisible();
  test.skip((await count.innerText()).trim() !== `${seededPoiCount} / ${seededPoiCount} POI`,
    'Dữ liệu đã bị spec khác thay đổi; chạy riêng: npm test -- --grep @readme');

  const map = page.getByRole('region', { name: 'Bản đồ các điểm tham quan' });
  await expect(map.locator('.leaflet-overlay-pane path.leaflet-interactive').first()).toBeVisible();
  await expect(page.locator('main').getByRole('alert')).toHaveCount(0);
  await expect(page.locator('.modal.show, [role="dialog"]:visible')).toHaveCount(0);
  await expect(page.locator('html')).toHaveAttribute('data-bs-theme', 'light');
  // Wait for real tiles, then let Leaflet finish its fit/zoom animation.
  await expect.poll(() => map.locator('img.leaflet-tile-loaded').evaluateAll(
    tiles => tiles.filter(t => (t as HTMLImageElement).naturalWidth >= 256).length),
    { timeout: 30_000 }).toBeGreaterThan(3);
  await page.waitForTimeout(1500);

  const path = fileURLToPath(new URL(`admin-pois-${info.project.name}.png`, folder));
  await page.screenshot({ path, animations: 'disabled' });
  await info.attach('readme-shot', { path, contentType: 'image/png' });
});
