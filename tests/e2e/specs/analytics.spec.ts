import { seedListens } from './analytics-seed';
import { seedPois } from './review-seed';
import { capture, expect, login, navigate, test } from './fixtures';

test('Thống kê: khu được nghe nhiều, khu chưa ai nghe, lọc tỉnh và khoảng thời gian @flow', async ({ page }, info) => {
  // Phone and laptop projects, repeats and retries share one database, so every attempt gets its own names.
  const tag = `${info.project.name} ${info.repeatEachIndex}.${info.retry}`;
  const heard = `Phố ẩm thực Thống kê (${tag})`;
  const shopA = `Quán thống kê A (${tag})`;
  const shopB = `Quán thống kê B (${tag})`;
  const old = `Chợ nghe lâu rồi (${tag})`;
  const quiet = `Khu chưa ai ghé (${tag})`;
  const province = 'Tỉnh Lạng Sơn';
  const at = { latitude: 21.85, longitude: 106.76 };
  seedPois([
    { name: heard, province, ...at, verified: true },
    { name: shopA, province, ...at, verified: true, parent: heard },
    { name: shopB, province, ...at, verified: true, parent: heard },
    { name: old, province, ...at, verified: true },
    { name: quiet, province, ...at },
  ]);
  seedListens([
    { poi: shopA, session: `thong-ke-1 ${tag}`, seconds: 120, count: 2 },
    { poi: shopB, session: `thong-ke-2 ${tag}`, seconds: 60 },
    { poi: old, session: `thong-ke-3 ${tag}`, seconds: 45, daysAgo: 20 },
  ]);

  await login(page);
  await navigate(page, 'Thống kê', '/analytics');
  await expect(page.getByRole('heading', { name: 'Thống kê', exact: true })).toBeVisible();

  // KPI row: each card has a value and a delta written in words, not just a colour.
  const kpis = page.getByRole('region', { name: 'Tổng quan số liệu' });
  await expect(kpis.locator('article')).toHaveCount(4);
  await expect(kpis.getByText(/so với 30 ngày trước|kỳ trước chưa có|Từ trước đến nay/).first()).toBeVisible();

  // Narrow the page to one province from the province bars; the choice lives in ?tinh=.
  const bars = page.getByRole('heading', { name: 'Lượt nghe theo tỉnh' }).locator('xpath=..');
  const provinceBar = bars.getByRole('button', { name: /^Lạng Sơn/ });
  await expect(provinceBar).toHaveAttribute('aria-pressed', 'false');
  await provinceBar.click();
  await expect(provinceBar).toHaveAttribute('aria-pressed', 'true');
  await expect(page).toHaveURL(/tinh=lang-son/);

  const topAreas = page.getByRole('heading', { name: 'Khu ẩm thực được nghe nhiều' }).locator('xpath=..');
  const quietList = page.getByRole('heading', { name: 'Khu chưa ai nghe' }).locator('xpath=..');

  // 30 days (default): the area counts its shops' listens; the area nobody heard is listed with reasons.
  const heardRow = topAreas.getByRole('row').filter({ hasText: heard });
  await expect(heardRow).toHaveCount(1);
  await expect(heardRow).toContainText('2 quán');
  await expect(heardRow.getByRole('cell').nth(3)).toHaveText('3');
  await expect(topAreas.getByRole('row').filter({ hasText: old })).toHaveCount(1);
  await expect(topAreas.getByRole('row').filter({ hasText: shopA })).toHaveCount(1); // shown as the area's top shop
  await expect(topAreas.getByRole('row').filter({ hasText: quiet })).toHaveCount(0);
  const quietItem = quietList.getByRole('link').filter({ hasText: quiet });
  await expect(quietItem).toHaveCount(1);
  await expect(quietItem).toContainText('Chưa duyệt');
  await expect(quietList.getByRole('link').filter({ hasText: heard })).toHaveCount(0);
  await capture(page, info, 'analytics-30d');

  // Switching to 7 days drops the area that was only heard 20 days ago from "heard" into "nobody heard".
  const ranges = page.getByRole('group', { name: 'Khoảng thời gian' });
  await expect(ranges.getByRole('button', { name: '30 ngày' })).toHaveAttribute('aria-pressed', 'true');
  await ranges.getByRole('button', { name: '7 ngày' }).click();
  await expect(ranges.getByRole('button', { name: '7 ngày' })).toHaveAttribute('aria-pressed', 'true');
  await expect(topAreas.getByRole('row').filter({ hasText: heard })).toHaveCount(1);
  await expect(topAreas.getByRole('row').filter({ hasText: old })).toHaveCount(0);
  await expect(quietList.getByRole('link').filter({ hasText: old })).toHaveCount(1);
  await expect(kpis.getByText(/so với 7 ngày trước|kỳ trước chưa có/).first()).toBeVisible();
  await capture(page, info, 'analytics-7d');

  // "Tất cả" has no previous period to compare with.
  await ranges.getByRole('button', { name: 'Tất cả' }).click();
  await expect(topAreas.getByRole('row').filter({ hasText: old })).toHaveCount(1);
  await expect(kpis.getByText('Từ trước đến nay').first()).toBeVisible();

  // Clicking the selected province again clears it.
  await provinceBar.click();
  await expect(provinceBar).toHaveAttribute('aria-pressed', 'false');
  await expect(page).not.toHaveURL(/tinh=/);
});
