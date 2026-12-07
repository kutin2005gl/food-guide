import AxeBuilder from '@axe-core/playwright';
import type { Page } from '@playwright/test';
import { DatabaseSync } from 'node:sqlite';
import { capture, expect, login, navigate, test } from './fixtures';
import { seedTourPois, tourSeed } from './journeys';
import { seedPois } from './review-seed';

// WCAG 2.0 A/AA, for states the generic page audit in pages.spec.ts never opens (editor, picker, print view).
async function expectNoAxeViolations(page: Page, state: string) {
  const { violations } = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa']).analyze();
  expect(violations.map(({ id, nodes }) => ({ rule: id, targets: nodes.map(node => node.target) })), `axe: ${state}`).toEqual([]);
}

async function adminHeaders(request: import('@playwright/test').APIRequestContext) {
  const api = process.env.E2E_PROXY_URL!;
  const response = await request.post(`${api}/api/Auth/login`, {
    data: { username: process.env.E2E_USERNAME, password: process.env.E2E_PASSWORD },
  });
  await expect(response).toBeOK();
  const { token } = await response.json();
  return { api, headers: { Authorization: `Bearer ${token}` } };
}

async function poiIdsByName(request: import('@playwright/test').APIRequestContext, names: string[]) {
  const { api, headers } = await adminHeaders(request);
  const response = await request.get(`${api}/api/Poi`, { headers });
  await expect(response).toBeOK();
  const pois: { id: number; name: string }[] = await response.json();
  return names.map(name => {
    const poi = pois.find(item => item.name === name);
    expect(poi, `POI "${name}" phải có trong API`).toBeTruthy();
    return poi!.id;
  });
}

test('Tour: API từ chối tour lẫn tỉnh, giao diện không cho thêm điểm tỉnh khác và hiện lỗi 400 @flow', async ({ page, request }, info) => {
  // Retries and repeats share one database, so every attempt gets its own names.
  const tag = `${info.project.name} ${info.repeatEachIndex}.${info.retry}`;
  const legacyName = `Tour cũ lẫn tỉnh (${tag})`;
  const seed = seedTourPois(legacyName);
  const [shopA, shopB, shopC, other] = await poiIdsByName(request, [...seed.shops, seed.otherProvince]);
  const { api, headers } = await adminHeaders(request);

  // API: a mixed-province request is refused with a Vietnamese message naming the provinces.
  const mixed = await request.post(`${api}/api/Tour`, {
    headers, data: { name: `Lẫn tỉnh (${tag})`, description: '', poiIds: [shopA, other] },
  });
  expect(mixed.status()).toBe(400);
  const message = await mixed.text();
  expect(message).toMatch(/Tour chỉ gồm điểm trong cùng một tỉnh\/thành\. Đang có: .*Lạng Sơn.*Sơn La/);
  const sameProvince = await request.post(`${api}/api/Tour`, {
    headers, data: { name: `Cùng tỉnh (${tag})`, description: '', poiIds: [shopA, shopB] },
  });
  expect(sameProvince.status()).toBe(200);

  // A tour saved before the rule keeps loading: write one straight into the database.
  const db = new DatabaseSync(process.env.E2E_DB!);
  try {
    db.exec('PRAGMA busy_timeout = 5000');
    const { lastInsertRowid } = db.prepare(
      "INSERT INTO Tours (Name, Description, IsActive, CreatedAt) VALUES (?, 'Tour lưu từ trước luật mới', 1, datetime('now'))",
    ).run(legacyName);
    const insertStop = db.prepare('INSERT INTO TourPois (TourId, PoiId, "Order") VALUES (?, ?, ?)');
    [shopA, shopB, other, shopC].forEach((poiId, index) => insertStop.run(lastInsertRowid, poiId, index + 1));
  } finally {
    db.close();
  }

  await login(page);
  await navigate(page, 'Tour', '/tours');
  await page.getByRole('tablist', { name: 'Miền' }).getByRole('tab', { name: /^Miền Bắc/ }).click();
  await page.getByRole('tabpanel').getByRole('button', { name: /^Lạng Sơn/ }).click();

  const card = page.locator('.tour-card').filter({ has: page.getByRole('heading', { name: legacyName, exact: true }) });
  await expect(card).toBeVisible();
  await card.getByRole('button', { name: `Sửa ${legacyName}` }).click();
  const editor = page.getByRole('region', { name: legacyName });
  await expect(editor).toBeVisible();
  await editor.getByRole('button', { name: /^Thêm điểm \(chỉ ở Lạng Sơn\)/ }).click();
  // The picker never offers a stop of another province, even for a tour that already has one.
  await expect(editor.getByRole('checkbox', { name: seed.otherProvince, exact: true })).toHaveCount(0);
  await expect(editor.getByRole('checkbox', { name: seed.shops[0], exact: true })).toBeVisible();
  await expect(editor.locator('.tour-stop-row.is-outside')).toContainText(seed.otherProvince);

  // Saving the old mixed tour is refused by the API and its message shows inline.
  await capture(page, info, 'tour-mixed-before-save');
  await editor.getByRole('button', { name: 'Lưu tour', exact: true }).click();
  const error = editor.getByRole('alert');
  await expect(error).toContainText(/Tour chỉ gồm điểm trong cùng một tỉnh\/thành\. Đang có: .*Lạng Sơn.*Sơn La/);
  await capture(page, info, 'tour-mixed-400');
  await expectNoAxeViolations(page, 'tour editor with picker and API error');

  // Removing the foreign stop fixes it.
  await editor.getByRole('button', { name: `Bỏ ${seed.otherProvince} khỏi tour` }).click();
  await editor.getByRole('button', { name: 'Lưu tour', exact: true }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Đã cập nhật tour.' })).toBeVisible();
  await expect(editor.getByRole('alert')).toHaveCount(0);
  await expect(editor.locator('.tour-stop-name')).toHaveText([seed.shops[0], seed.shops[1], seed.shops[2]]);
  expect(tourSeed(legacyName).shops).toEqual(seed.shops);
});

test('Tour: số trên tab miền và thẻ tỉnh là số tour, không phải số điểm @flow', async ({ page, request }, info) => {
  const tag = `${info.project.name} ${info.repeatEachIndex}.${info.retry}`;
  // Four approved points in Lạng Sơn and one in Sơn La: point counts and tour counts cannot be mistaken for each other.
  seedTourPois(`Đếm tour (${tag})`);
  const { api, headers } = await adminHeaders(request);
  const response = await request.get(`${api}/api/Tour`, { headers });
  await expect(response).toBeOK();
  const total = ((await response.json()) as unknown[]).length;

  await login(page);
  await navigate(page, 'Tour', '/tours');
  const tabs = page.getByRole('tablist', { name: 'Miền' });
  await expect(tabs.getByRole('tab', { name: /^Toàn quốc/ }).locator('.region-tab-count')).toHaveText(String(total));
  await tabs.getByRole('tab', { name: /^Miền Bắc/ }).click();
  const cards = page.getByRole('tabpanel').locator('.region-card');
  await expect(cards.filter({ hasText: 'Sơn La' })).toBeVisible();
  // Every card's big number equals the tour count in its summary line, and the cards add up to the tab.
  let sum = 0;
  for (const card of await cards.all()) {
    const tours = Number((await card.locator('.region-card-sub').innerText()).match(/^(\d+) tour/)?.[1] ?? 0);
    await expect(card.locator('.region-card-total')).toHaveText(String(tours));
    sum += tours;
  }
  await expect(tabs.getByRole('tab', { name: /^Miền Bắc/ }).locator('.region-tab-count')).toHaveText(String(sum));
});

test('Tour: bấm Tạo tour khi chưa chọn tỉnh thì nhắc chọn tỉnh @flow', async ({ page }) => {
  await login(page);
  await navigate(page, 'Tour', '/tours');
  await page.getByRole('button', { name: 'Tạo tour', exact: true }).click();
  await expect(page.getByRole('alert').filter({ hasText: 'Hãy chọn một tỉnh/thành' })).toBeVisible();
  await expect(page.getByRole('region', { name: 'Tạo tour mới' })).toHaveCount(0);
});

test('Mã QR: chọn 2 mã, xem bản in có 2 thẻ và chọn tất cả của tỉnh @flow', async ({ page }, info) => {
  const tag = `${info.project.name} ${info.repeatEachIndex}.${info.retry}`;
  const area = `Phố ẩm thực Lai Châu (${tag})`;
  const shops = [`Quán Lai Châu A (${tag})`, `Quán Lai Châu B (${tag})`];
  seedPois([
    { name: area, province: 'Tỉnh Lai Châu', category: 'pho_am_thuc', latitude: 22.3964, longitude: 103.4582, verified: true },
    ...shops.map((name, i) => ({
      name, province: 'Tỉnh Lai Châu', latitude: 22.3964 + i / 1000, longitude: 103.4582, verified: true, parent: area,
    })),
  ]);

  await login(page);
  await navigate(page, 'Mã QR', '/qr');
  await page.getByRole('tablist', { name: 'Miền' }).getByRole('tab', { name: /^Miền Bắc/ }).click();
  await page.getByRole('tabpanel').getByRole('button', { name: /^Lai Châu/ }).click();
  await expect(page).toHaveURL(/tinh=lai-chau/);

  // Grouped as area ▸ shops, each with a real QR image.
  const group = page.getByRole('region', { name: new RegExp(`^${area.replace(/[()]/g, '\\$&')}`) });
  await expect(group.locator('.qr-card h3')).toHaveText([area, ...shops]);
  const image = group.getByRole('img', { name: `QR ${shops[0]}`, exact: true });
  await expect(image).toBeVisible();
  await expect.poll(() => image.evaluate(img => (img as HTMLImageElement).naturalWidth)).toBeGreaterThan(0);
  await expect(page.getByRole('button', { name: /^In mã đã chọn$/ })).toBeDisabled();

  // "Chọn tất cả N mã của Lai Châu", then clear and pick exactly two.
  const selectAll = page.getByRole('checkbox', { name: /^Chọn tất cả \d+ mã của Lai Châu$/ });
  await expect(selectAll).toBeVisible();
  const total = Number((await selectAll.evaluate(input => input.closest('label')!.textContent!)).match(/\d+/)![0]);
  await selectAll.check();
  expect(total).toBeGreaterThanOrEqual(3);
  await expect(page.getByRole('button', { name: `In ${total} mã đã chọn`, exact: true })).toBeEnabled();
  await page.getByRole('button', { name: 'Bỏ chọn tất cả' }).click();
  await expect(page.getByRole('button', { name: /^In mã đã chọn$/ })).toBeDisabled();
  await expectNoAxeViolations(page, 'QR province view');

  await page.getByRole('checkbox', { name: `Chọn ${shops[0]}`, exact: true }).check();
  await page.getByRole('checkbox', { name: `Chọn ${shops[1]}`, exact: true }).check();
  const print = page.getByRole('button', { name: 'In 2 mã đã chọn', exact: true });
  await expect(print).toBeEnabled();
  await capture(page, info, 'qr-selected');

  // The print view has one card per code, with the POI name under the QR.
  await print.click();
  const dialog = page.getByRole('dialog', { name: 'Bản in · 2 mã QR' });
  await expect(dialog).toBeVisible();
  await expect(dialog.locator('.qr-print-card')).toHaveCount(2);
  for (const name of shops) {
    const card = dialog.locator('.qr-print-card').filter({ hasText: name });
    await expect(card.locator('.qr-print-name')).toHaveText(name);
    const qr = card.getByRole('img', { name: `QR ${name}`, exact: true });
    await expect.poll(() => qr.evaluate(img => (img as HTMLImageElement).naturalWidth)).toBeGreaterThan(0);
  }
  await expect(dialog.getByRole('button', { name: 'Đóng bản in' })).toBeFocused();
  await capture(page, info, 'qr-print-view');
  await expectNoAxeViolations(page, 'QR print view');

  // On paper only the cards remain: the page behind is hidden, so no menu or buttons are printed.
  await page.emulateMedia({ media: 'print' });
  await expect(page.locator('.qr-grid:visible')).toHaveCount(0);
  await expect(page.locator('.qr-print-toolbar:visible')).toHaveCount(0);
  await expect(page.locator('.sidebar:visible, .bottom-nav:visible')).toHaveCount(0);
  await expect(dialog.locator('.qr-print-card').first()).toBeVisible();
  await page.emulateMedia({ media: 'screen' });

  // Escape closes the print view (the toolbar was hidden for print, so put the focus back first).
  await dialog.getByRole('button', { name: 'Đóng bản in' }).focus();
  await page.keyboard.press('Escape');
  await expect(dialog).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'In 2 mã đã chọn', exact: true })).toBeVisible();
});
