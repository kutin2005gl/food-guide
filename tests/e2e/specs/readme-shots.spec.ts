import { DatabaseSync } from 'node:sqlite';
import { fileURLToPath } from 'node:url';
import type { Page, TestInfo } from '@playwright/test';
import { expect, homeHeading, login, navigate, seededArea, seededPoi, test } from './fixtures';
import { seedPois, type SeedPoi } from './review-seed';
import { seedListens } from './analytics-seed';

// Regenerates the README screenshots: `npm test -- --grep @readme`.
const folder = new URL('../../../docs/images/screenshots/', import.meta.url);
// The Vĩnh Khánh area and its seven food stalls seeded by the WebAPI.
const seededPoiCount = 8;
// Shown on the review page as "Nguồn nhập": a real-looking source instead of the seed helper's e2e marker.
const demoSource = 'osm-overpass';

// Adds demo POIs (Vietnamese names) to the throwaway database, tagged so the guard below ignores them.
function seedDemoPois(pois: SeedPoi[]) {
  seedPois(pois);
  const db = new DatabaseSync(process.env.E2E_DB!);
  try {
    db.exec('PRAGMA busy_timeout = 5000');
    const update = db.prepare('UPDATE Pois SET DataSource = ? WHERE DataSource = \'e2e-import\' AND Name = ?');
    for (const poi of pois) update.run(demoSource, poi.name);
  } finally {
    db.close();
  }
}

// This machine may have no route to OpenStreetMap, so the fixtures answer tile requests with
// a transparent image. Paint a neutral map colour behind the empty tiles instead of waiting.
const mapBackground = '.leaflet-container { background: #e9ece6 !important; }';

async function openSeeded(page: Page) {
  // Other specs add POIs to the shared database. Shoot only the seeded data,
  // so a full run never rewrites the committed images with test POIs.
  // Rows this file inserts itself carry demoSource and are not counted.
  const db = new DatabaseSync(process.env.E2E_DB!);
  let count: number;
  try {
    db.exec('PRAGMA busy_timeout = 5000');
    count = (db.prepare('SELECT COUNT(*) AS n FROM Pois WHERE COALESCE(DataSource, \'\') <> ?').get(demoSource) as { n: number }).n;
  } finally {
    db.close();
  }
  test.skip(count !== seededPoiCount, `Dữ liệu đã bị spec khác thay đổi (${count} POI); chạy riêng: npm test -- --grep @readme`);
  await login(page);
}

async function shoot(page: Page, info: TestInfo, name: string) {
  await expect(page.locator('main').getByRole('alert')).toHaveCount(0);
  await expect(page.locator('.modal.show, [role="dialog"]:visible')).toHaveCount(0);
  await expect(page.locator('html')).toHaveAttribute('data-bs-theme', 'light');
  await expect(page.locator('.sidebar, .bottom-nav').first()).toBeVisible();
  await page.addStyleTag({ content: mapBackground });
  await page.mouse.move(0, 0);
  await page.waitForTimeout(1200); // let Leaflet finish its fit/zoom animation
  const path = fileURLToPath(new URL(`${name}.png`, folder));
  await page.screenshot({ path, animations: 'disabled' });
  await info.attach(name, { path, contentType: 'image/png' });
}

async function heading(page: Page, name: string) {
  await expect(page.getByRole('heading', { name, exact: true, level: 1 })).toBeVisible();
}

const mapOf = (page: Page) => page.getByRole('region', { name: 'Bản đồ các điểm tham quan' });

test('Ảnh README trang Điểm đến @readme', async ({ page }, info) => {
  await openSeeded(page);
  await expect(mapOf(page).locator('.leaflet-overlay-pane path.leaflet-interactive').first()).toBeVisible();
  await expect(page.getByRole('tablist', { name: 'Miền' }).getByRole('tab', { name: /^Miền Nam/ })).toBeVisible();
  // Open the seeded area so the list shows it with its seven shops.
  await page.getByRole('button', { name: `Mở các quán của ${seededArea}`, exact: true }).click();
  await expect(page.locator('.poi-row.is-child')).toHaveCount(7);
  await page.evaluate(() => {
    (document.activeElement as HTMLElement | null)?.blur();
    window.scrollTo(0, 0);
  });
  // On the laptop the list starts below the fold: begin the shot at the region tabs.
  if (info.project.name === 'laptop') {
    await page.getByRole('tablist', { name: 'Miền' }).evaluate(tabs => tabs.scrollIntoView({ block: 'start' }));
  }
  await shoot(page, info, `admin-pois-${info.project.name}`);
});

test('Ảnh README trang Tour @readme', async ({ page }, info) => {
  await openSeeded(page);
  await navigate(page, 'Tour', '/tours');
  await heading(page, 'Tour');
  await expect(page.getByRole('heading', { name: /Food Tour Vĩnh Khánh/ })).toBeVisible();
  if (info.project.name === 'laptop') {
    // Open the tour so the route map next to the list is not an empty placeholder.
    await page.getByRole('button', { name: /^Sửa/ }).first().click();
    await expect(page.locator('.tour-map-pin').first()).toBeVisible();
  }
  await shoot(page, info, `admin-tours-${info.project.name}`);
});

// Remaining pages: laptop only.
const laptopPages = [
  { file: 'home', link: 'Tổng quan', path: '/', title: homeHeading },
  { file: 'translations', link: 'Nội dung thuyết minh', path: '/translations', title: 'Nội dung thuyết minh' },
  { file: 'audio', link: 'Quản lý Audio', path: '/audio', title: 'Audio thuyết minh' },
  { file: 'qr', link: 'Mã QR', path: '/qr', title: 'Mã QR' },
  { file: 'review', link: 'Duyệt dữ liệu', path: '/duyet-du-lieu', title: 'Duyệt dữ liệu' },
  { file: 'analytics', link: 'Thống kê', path: '/analytics', title: 'Thống kê' },
  { file: 'monitoring', link: 'Giám sát', path: '/monitoring', title: 'Giám sát hệ thống' },
  { file: 'users', link: 'Tài khoản', path: '/users', title: 'Tài khoản' },
];

for (const route of laptopPages) {
  test(`Ảnh README trang ${route.link} @readme`, async ({ page }, info) => {
    test.skip(info.project.name !== 'laptop', 'Chỉ chụp bản laptop');
    await openSeeded(page);
    if (route.file === 'review') {
      seedDemoPois([
        { name: 'Bún mắm Cô Ba', province: 'Thành phố Cần Thơ',latitude: 10.0452, longitude: 105.7469,
          address: '12 Hai Bà Trưng, Ninh Kiều, Cần Thơ', openingHours: '06:00 - 21:00',
          description: 'Quán bún mắm lâu năm gần bến Ninh Kiều.' },
        { name: 'Bánh xèo Ba Hải', province: 'Thành phố Đà Nẵng',latitude: 16.0678, longitude: 108.2208,
          address: '45 Hoàng Diệu, Hải Châu, Đà Nẵng', openingHours: '10:00 - 22:00',
          description: 'Bánh xèo giòn kiểu miền Trung.' },
        { name: 'Cơm tấm Thuận Kiều', province: 'Thành phố Hồ Chí Minh',latitude: 10.7547, longitude: 106.6634,
          address: '263 Trần Hưng Đạo, Quận 1, TP. Hồ Chí Minh', openingHours: '05:30 - 14:00' },
      ]);
    }
    if (route.file === 'analytics') {
      seedDemoPois([
        { name: 'Chợ đêm Ninh Kiều', province: 'Thành phố Cần Thơ', latitude: 10.0341, longitude: 105.7882, verified: true },
        { name: 'Mì Quảng Bà Mua', province: 'Thành phố Đà Nẵng', latitude: 16.0605, longitude: 108.2230, verified: true },
        { name: 'Phở Hòa Pasteur', province: 'Thành phố Hồ Chí Minh', latitude: 10.7861, longitude: 106.6911, verified: true },
      ]);
      seedListens([
        { poi: seededPoi, session: 'khach-a', count: 6, seconds: 95 },
        { poi: seededPoi, session: 'khach-b', count: 4, seconds: 70, daysAgo: 2 },
        { poi: 'Chợ đêm Ninh Kiều', session: 'khach-c', count: 5, seconds: 120, daysAgo: 1 },
        { poi: 'Mì Quảng Bà Mua', session: 'khach-d', count: 3, seconds: 80, daysAgo: 3 },
        { poi: 'Phở Hòa Pasteur', session: 'khach-e', count: 7, seconds: 105, daysAgo: 5 },
      ]);
    }
    await navigate(page, route.link, route.path === '/' ? '' : route.path);
    await heading(page, route.title);
    if (route.file === 'translations' || route.file === 'audio') {
      // Pick a shop so the detail pane next to the list is filled.
      await page.locator('.cb-row').filter({ hasText: seededArea }).locator('button[aria-expanded]').click();
      await page.locator('.cb-row-main').filter({ hasText: seededPoi }).click();
      const detail = route.file === 'translations' ? '#content-detail-title' : '#audio-detail-title';
      await expect(page.locator(detail)).toHaveText(seededPoi);
      if (route.file === 'audio') await expect(page.locator('.audio-track')).toHaveCount(6);
      await page.evaluate(() => {
        (document.activeElement as HTMLElement | null)?.blur();
        window.scrollTo(0, 0);
      });
    }
    if (route.file === 'qr') {
      await page.getByLabel('Tìm khắp cả nước').fill(seededPoi);
      const qr = page.getByRole('img', { name: `QR ${seededPoi}`, exact: true });
      await expect(qr).toBeVisible();
      await expect.poll(() => qr.evaluate(img => (img as HTMLImageElement).naturalWidth)).toBeGreaterThan(0);
      await page.evaluate(() => (document.activeElement as HTMLElement | null)?.blur());
    }
    if (route.file === 'monitoring') {
      await expect(page.getByRole('heading', { name: 'Bảo mật đăng nhập · 24 giờ' })).toBeVisible();
      // The runner's throwaway admin account is called e2e-admin; show a plain name instead.
      await page.evaluate(() => {
        const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
        for (let node = walker.nextNode(); node; node = walker.nextNode()) {
          node.textContent = node.textContent!.replaceAll('e2e-admin', 'admin');
        }
      });
    }
    if (route.file === 'analytics') await expect(page.getByRole('region', { name: 'Tổng quan số liệu' })).toBeVisible();
    if (route.file === 'monitoring') await expect(page.locator('.service-card')).toHaveCount(6);
    if (route.file === 'users') await expect(page.getByRole('region', { name: 'Tổng quan tài khoản' })).toBeVisible();
    await shoot(page, info, `admin-${route.file}`);
  });
}
