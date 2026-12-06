import AxeBuilder from '@axe-core/playwright';
import type { Page } from '@playwright/test';
import { capture, expect, homeHeading, login, navigate, openLogin, seededPoi, seededTour, test } from './fixtures';

const pages = [
  { name: 'Đăng nhập', path: '/login', heading: 'Đăng nhập Admin', target: 'form .fg-btn-primary' },
  { name: 'Tổng quan', path: '/', heading: homeHeading, target: 'main .fg-btn-primary' },
  { name: 'Điểm đến', path: '/pois', heading: 'Điểm đến', target: 'main .fg-btn-primary' },
  { name: 'Tour', path: '/tours', heading: 'Tour', target: 'main .fg-btn-primary' },
  { name: 'Mã QR', path: '/qr', heading: 'Mã QR', target: '.qr-actions .fg-btn' },
  { name: 'Thống kê', path: '/analytics', heading: 'Thống kê', target: 'main .range-option' },
  { name: 'Giám sát', path: '/monitoring', heading: 'Giám sát hệ thống', target: 'main .fg-btn-primary' },
  { name: 'Tài khoản', path: '/users', heading: 'Tài khoản', target: 'main .fg-btn-primary' },
  { name: 'Nội dung thuyết minh', path: '/translations', heading: 'Nội dung thuyết minh', target: '#content-search' },
  { name: 'Quản lý Audio', path: '/audio', heading: 'Audio thuyết minh', target: '#audio-search' },
  { name: 'Quản lý Ngôn ngữ', path: '/languagesetting', heading: 'Cấu hình ngôn ngữ', target: 'main .fg-btn-primary' },
];

const ready: Record<string, (page: Page) => Promise<void>> = {
  '/pois': async page => {
    await expect(page.getByRole('tablist', { name: 'Miền' })).toBeVisible();
    await expect(page.getByRole('region', { name: 'Bản đồ các điểm tham quan' })).toBeVisible();
    await expect(page.locator('.leaflet-overlay-pane path.leaflet-interactive').first()).toBeVisible();
  },
  '/tours': async page => {
    await expect(page.getByRole('tablist', { name: 'Miền' })).toBeVisible();
    await expect(page.getByRole('heading', { name: seededTour })).toBeVisible();
  },
  '/qr': async page => {
    await expect(page.getByRole('tablist', { name: 'Miền' })).toBeVisible();
    // Region lists are paged, so find the seeded POI by searching the whole country.
    await page.getByLabel('Tìm khắp cả nước').fill(seededPoi);
    const image = page.getByRole('img', { name: `QR ${seededPoi}`, exact: true });
    await expect(image).toBeVisible();
    await expect.poll(() => image.evaluate(img => (img as HTMLImageElement).naturalWidth)).toBeGreaterThan(0);
    const card = page.locator('.qr-card').filter({ has: image });
    await expect(card.getByRole('link', { name: 'Mở trang giới thiệu' })).toHaveAttribute('href', /\/p\/\d+$/);
    await expect(card.getByRole('link', { name: `Tải PNG mã QR ${seededPoi}` })).toHaveAttribute('download', /\.png$/);
    await expect(card.getByRole('button', { name: `Sao chép link của ${seededPoi}` })).toBeVisible();
  },
  '/analytics': async page => {
    await expect(page.getByRole('region', { name: 'Tổng quan số liệu' })).toBeVisible();
    await expect(page.getByRole('tablist', { name: 'Miền' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Khu ẩm thực được nghe nhiều' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Khu chưa ai nghe' })).toBeVisible();
  },
  '/monitoring': async page => {
    await expect(page.getByRole('status', { name: 'Tổng trạng thái' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Dịch vụ', exact: true })).toBeVisible();
    const cards = page.locator('.service-card');
    await expect(cards).toHaveCount(6);
    // Every card says its state in words, not only in colour.
    await expect(cards.locator('.state-label')).toHaveText(Array(6).fill(/^\s*(ỔN|CẢNH BÁO|LỖI|CHƯA BẬT)\s*$/));
    await expect(page.getByRole('heading', { name: 'Hiệu năng API · 60 phút qua' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Bảo mật đăng nhập · 24 giờ' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Máy chủ', exact: true })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Lỗi & cảnh báo gần đây' })).toBeVisible();

    // The test API runs with a dummy Azure key: Speech must not look healthy.
    await expect(cards.filter({ hasText: 'Azure Speech' }).locator('.state-label')).toHaveText(/LỖI|CHƯA BẬT/);

    const errors = page.getByRole('group', { name: 'Mức độ' });
    await expect(errors.getByRole('button', { name: 'Tất cả' })).toHaveAttribute('aria-pressed', 'true');
    await errors.getByRole('button', { name: 'Lỗi', exact: true }).click();
    await expect(errors.getByRole('button', { name: 'Lỗi', exact: true })).toHaveAttribute('aria-pressed', 'true');
    await errors.getByRole('button', { name: 'Tất cả' }).click();

    await page.getByRole('button', { name: 'Kiểm tra lại ngay' }).click();
    await expect(page.getByRole('button', { name: 'Kiểm tra lại ngay' })).toBeEnabled();
  },
  '/users': async page => {
    await expect(page.getByRole('region', { name: 'Tổng quan tài khoản' })).toBeVisible();
    await expect(page.getByRole('tablist', { name: 'Miền' })).toBeVisible();
    // The "Theo người" view lists every account, including the signed-in admin.
    await page.getByRole('button', { name: 'Theo người', exact: true }).click();
    await expect(page.getByRole('row').filter({ hasText: process.env.E2E_USERNAME! })).toBeVisible();
    await page.getByRole('button', { name: 'Theo khu', exact: true }).click();
    await expect(page.getByRole('tablist', { name: 'Miền' })).toBeVisible();
  },
  '/translations': async page => {
    await expect(page.getByLabel('Tìm khắp cả nước')).toBeVisible();
    await expect(page.getByRole('tablist', { name: 'Miền' })).toBeVisible();
    await expect(page.getByRole('group', { name: 'Lọc' }).getByRole('button', { name: 'Thiếu bản dịch' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Dịch tất cả' })).toHaveCount(0);
  },
  '/audio': async page => {
    await expect(page.getByLabel('Tìm khắp cả nước')).toBeVisible();
    await expect(page.getByRole('tablist', { name: 'Miền' })).toBeVisible();
    await expect(page.getByRole('group', { name: 'Lọc' }).getByRole('button', { name: 'Nghe được' })).toBeVisible();
  },
  '/languagesetting': async page => {
    await expect(page.getByRole('table')).toBeVisible();
  },
};

for (const route of pages) {
  test(`Trang ${route.name} @page`, async ({ page }, info) => {
    if (route.path === '/login') {
      await openLogin(page);
    } else {
      await login(page);
      if (route.path !== '/pois') await navigate(page, route.name, route.path);
    }

    await expect(page.getByRole('heading', { name: route.heading, exact: true })).toBeVisible();
    await ready[route.path]?.(page);
    await expect(page.locator('main').getByRole('alert')).toHaveCount(0);
    await expect(page.locator('html')).toHaveAttribute('data-bs-theme', 'light');

    const slug = route.path.slice(1) || 'home';
    await capture(page, info, slug);

    // Report every finding before evaluating the audit assertions.
    const size = await page.evaluate(() => {
      const { clientWidth, scrollWidth } = document.documentElement;
      return { clientWidth, scrollWidth };
    });
    const controls = page.locator([
      `${route.target}:visible`,
      '.navbar-toggler:visible',
      '.bottom-nav a:visible',
    ].join(', '));
    await expect(page.locator(`${route.target}:visible`).first()).toBeVisible();
    const targets = await controls.evaluateAll(elements => elements.map(element => {
      const { width, height } = element.getBoundingClientRect();
      const name = element.getAttribute('aria-label') || element.textContent?.trim().replace(/\s+/g, ' ');
      return { name, width, height };
    }));
    const smallTargets = targets.filter(({ width, height }) => width < 44 || height < 44);
    const axe = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa']).analyze();
    const violations = axe.violations.map(({ id, impact, helpUrl, nodes }) => ({
      rule: id, impact, helpUrl, nodeCount: nodes.length, targets: nodes.map(node => node.target),
    }));
    await info.attach('audit.json', {
      contentType: 'application/json',
      body: JSON.stringify({ page: route.name, path: route.path, size, smallTargets, violations }, null, 2),
    });

    expect.soft(size.scrollWidth, `Tràn ngang tại ${route.path}`).toBeLessThanOrEqual(size.clientWidth);
    expect.soft(smallTargets, 'Mục tiêu chạm nhỏ hơn 44 × 44 CSS px').toEqual([]);
    expect.soft(violations, 'Vi phạm WCAG 2.0 A/AA (axe)').toEqual([]);
  });
}
