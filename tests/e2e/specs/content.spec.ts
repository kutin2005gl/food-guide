import { randomUUID } from 'node:crypto';
import type { APIRequestContext, Page } from '@playwright/test';
import { capture, expect, login, navigate, openLogin, openMainMenu, test, waitForPoiPageAfterLogin } from './fixtures';
import { seedPois } from './review-seed';

type Names = { tag: string; area: string; bun: string; com: string };

// Retries and repeats share one database, so every attempt gets its own names.
// "Bún" sorts before "Cơm", which fixes the order of the shops under their area.
function seedArea(info: { project: { name: string }; repeatEachIndex: number; retry: number }, word: string): Names {
  const tag = `${info.project.name} ${info.repeatEachIndex}.${info.retry}`;
  const names = {
    tag,
    area: `Phố ${word} Cà Mau (${tag})`,
    bun: `Quán bún riêu ${word} (${tag})`,
    com: `Quán cơm tấm ${word} (${tag})`,
  };
  seedPois([
    { name: names.area, province: 'Tỉnh Cà Mau', category: 'pho_am_thuc', latitude: 9.1769, longitude: 105.1524, verified: true },
    { name: names.bun, province: 'Tỉnh Cà Mau', parent: names.area, latitude: 9.1771, longitude: 105.1526, verified: true },
    { name: names.com, province: 'Tỉnh Cà Mau', parent: names.area, latitude: 9.1767, longitude: 105.1522, verified: true },
  ]);
  return names;
}

async function adminHeaders(request: APIRequestContext) {
  const api = process.env.E2E_PROXY_URL!;
  const response = await request.post(`${api}/api/Auth/login`, {
    data: { username: process.env.E2E_USERNAME, password: process.env.E2E_PASSWORD },
  });
  await expect(response).toBeOK();
  const { token } = await response.json();
  return { api, headers: { Authorization: `Bearer ${token}` } };
}

async function poiIdByName(request: APIRequestContext, name: string) {
  const { api, headers } = await adminHeaders(request);
  const all = await request.get(`${api}/api/Poi`, { headers });
  await expect(all).toBeOK();
  const poi = (await all.json()).find((p: { name: string }) => p.name === name);
  expect(poi, `POI ${name}`).toBeTruthy();
  return poi.id as number;
}

// Saves the Vietnamese text only (no machine translation), like the "Lưu nội dung" button.
async function saveVietnamese(request: APIRequestContext, poiId: number, text: string) {
  const { api, headers } = await adminHeaders(request);
  await expect(await request.post(`${api}/api/Translation`, {
    headers, data: { poiId, language: 'vi', text, translate: false },
  })).toBeOK();
}

async function searchNationwide(page: Page, term: string) {
  await page.getByLabel('Tìm khắp cả nước').fill(term);
}

test('Nội dung thuyết minh: tìm quán, sửa bản gốc tiếng Việt và lọc theo trạng thái @flow', async ({ page, request }, info) => {
  const { area, bun, com } = seedArea(info, 'ẩm thực nội dung');
  const names = page.locator('.cb-row-name');

  await login(page);
  await navigate(page, 'Nội dung thuyết minh', '/translations');
  await expect(page.getByRole('heading', { name: 'Nội dung thuyết minh', exact: true })).toBeVisible();
  await expect(page.getByRole('tablist', { name: 'Miền' })).toBeVisible();
  await expect(page.locator('.content-lede')).toContainText('điểm đã có bài thuyết minh đủ 6 ngôn ngữ');

  // Find a shop by name from anywhere in the country: it appears under its area.
  await searchNationwide(page, com);
  await expect(names).toHaveText([area, com]);
  await page.locator('.cb-row-main').filter({ hasText: com }).click();
  await expect(page.locator('#content-detail-title')).toHaveText(com);
  await expect(page.locator('.editor-crumb')).toHaveText(`Miền Nam › Cà Mau › ${area}`);
  await expect(page.locator('.editor-state')).toContainText('Chưa có bài');
  await expect(page.getByRole('button', { name: 'Nghe thử bằng trình duyệt' })).toBeDisabled();
  await expect(page.getByRole('button', { name: 'Dịch tất cả' })).toHaveCount(0);
  await capture(page, info, 'content-no-text');

  // Write and save the Vietnamese source text.
  const text = `Cơm tấm nướng than, sườn bì chả, sửa lúc ${randomUUID().slice(0, 8)}.`;
  await page.getByLabel('Bài thuyết minh tiếng Việt (bản gốc)').fill(text);
  await expect(page.getByRole('button', { name: 'Nghe thử bằng trình duyệt' })).toBeEnabled();
  await page.getByRole('button', { name: 'Lưu nội dung' }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Đã lưu bản gốc' })).toBeVisible();
  await expect(page.locator('.editor-state')).toContainText('Thiếu bản dịch');
  await expect(page.getByRole('button', { name: /^Dịch lại 5 ngôn ngữ$/ })).toBeVisible();
  const id = await poiIdByName(request, com);
  const { api } = await adminHeaders(request);
  const saved = await (await request.get(`${api}/api/Translation/${id}`)).json();
  expect(saved.find((t: { language: string }) => t.language === 'vi').text).toBe(text);
  // The other languages are untouched by "Lưu nội dung".
  expect(saved.filter((t: { language: string }) => t.language !== 'vi')).toHaveLength(0);
  await capture(page, info, 'content-saved');

  // The language tabs show a state in words; a language without text explains what to do.
  await page.getByRole('button', { name: /^English/ }).click();
  await expect(page.getByText('Chưa có bản dịch English.')).toBeVisible();

  // Status chips: the shop with text is "Thiếu bản dịch", the others have no text yet.
  await searchNationwide(page, area);
  await expect(names).toHaveText([area, bun, com]);
  const chips = page.getByRole('group', { name: 'Lọc' });
  await chips.getByRole('button', { name: 'Thiếu bản dịch' }).click();
  await expect(chips.getByRole('button', { name: 'Thiếu bản dịch' })).toHaveAttribute('aria-pressed', 'true');
  await expect(names).toHaveText([area, com]);
  await chips.getByRole('button', { name: 'Chưa có bài' }).click();
  await expect(names).toHaveText([area, bun]);
  await chips.getByRole('button', { name: 'Đủ 6 ngôn ngữ' }).click();
  await expect(page.getByRole('heading', { name: 'Không tìm thấy điểm phù hợp' })).toBeVisible();
  await chips.getByRole('button', { name: 'Tất cả' }).click();
  await expect(names).toHaveText([area, bun, com]);
  await capture(page, info, 'content-list');
});

test('Audio: duyệt khu ▸ quán, trạng thái từng ngôn ngữ và xác nhận trước khi tạo lại @flow', async ({ page, request }, info) => {
  const { area, bun, com } = seedArea(info, 'ẩm thực audio');
  await saveVietnamese(request, await poiIdByName(request, com), 'Bài thuyết minh tiếng Việt của quán cơm tấm.');
  const names = page.locator('.cb-row-name');

  await login(page);
  await navigate(page, 'Quản lý Audio', '/audio');
  await expect(page.getByRole('heading', { name: 'Audio thuyết minh', exact: true })).toBeVisible();
  await searchNationwide(page, area);
  await expect(names).toHaveText([area, bun, com]);
  await expect(page.locator('.cb-row-main').filter({ hasText: com }).locator('.cb-badge')).toHaveText('1 thứ tiếng');
  await expect(page.locator('.cb-row-main').filter({ hasText: bun }).locator('.cb-badge')).toHaveText('Chưa có bài');

  // A shop with text: only the Vietnamese track is ready.
  await page.locator('.cb-row-main').filter({ hasText: com }).click();
  await expect(page.locator('#audio-detail-title')).toHaveText(com);
  const tracks = page.locator('.audio-track');
  await expect(tracks).toHaveCount(6);
  await expect(tracks.first().locator('.audio-state')).toHaveText('Nghe được');
  await expect(tracks.nth(1).locator('.audio-state')).toHaveText('Chưa có');
  // Server MP3 state is read-only: nothing was generated, and tracks without text show no MP3 label.
  await expect(tracks.first().locator('.audio-server')).toHaveText('Chưa tạo MP3');
  await expect(tracks.nth(1).locator('.audio-server')).toHaveCount(0);
  await expect(tracks.first().getByRole('button', { name: 'Nghe thử Tiếng Việt' })).toBeEnabled();
  await capture(page, info, 'audio-ready');

  // "Tạo lại" asks first (Azure costs money); cancelling does nothing.
  await tracks.first().getByRole('button', { name: 'Tạo lại audio Tiếng Việt' }).click();
  const confirm = page.getByRole('group', { name: 'Xác nhận tạo lại audio Tiếng Việt' });
  await expect(confirm).toContainText('Azure');
  await expect(confirm.getByRole('button', { name: 'Xác nhận tạo lại' })).toBeVisible();
  await capture(page, info, 'audio-confirm');
  await confirm.getByRole('button', { name: 'Hủy' }).click();
  await expect(confirm).toHaveCount(0);

  // A shop without text has no audio and points to the content page.
  await page.locator('.cb-row-main').filter({ hasText: bun }).click();
  await expect(page.locator('#audio-detail-title')).toHaveText(bun);
  await expect(tracks.locator('.audio-state')).toHaveText(Array(6).fill('Chưa có'));
  await expect(tracks.first().getByRole('button', { name: 'Tạo lại audio Tiếng Việt' })).toBeDisabled();
  await expect(page.getByText('Điểm chưa có bài thuyết minh sẽ không có audio.')).toBeVisible();
  await expect(page.getByRole('link', { name: 'Nội dung thuyết minh', exact: true }).last()).toHaveAttribute('href', '/translations');

  // Chips.
  const chips = page.getByRole('group', { name: 'Lọc' });
  await chips.getByRole('button', { name: 'Nghe được' }).click();
  await expect(names).toHaveText([area, com]);
  await chips.getByRole('button', { name: 'Chưa có bài' }).click();
  await expect(names).toHaveText([area, bun]);
});

async function logout(page: Page) {
  const nav = await openMainMenu(page);
  await nav.getByRole('button', { name: 'Đăng xuất' }).click();
  await expect(page).toHaveURL(/\/login$/);
}

test('Staff giữ cả khu thấy khu và các quán ở Nội dung thuyết minh và Audio @flow', async ({ page, request }, info) => {
  const { area, bun, com } = seedArea(info, 'ẩm thực staff');
  const poiId = await poiIdByName(request, area);
  const { api, headers } = await adminHeaders(request);
  const username = `e2e-content-${randomUUID()}`;
  const password = randomUUID();
  await expect(await request.post(`${api}/api/Auth/register`, {
    headers, data: { username, password, fullName: 'Ban quản lý khu', role: 'Staff', poiId },
  })).toBeOK();

  await openLogin(page);
  await page.getByLabel('Tài khoản', { exact: true }).fill(username);
  await page.getByLabel('Mật khẩu', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
  await waitForPoiPageAfterLogin(page);

  const names = page.locator('.cb-row-name');
  await navigate(page, 'Nội dung thuyết minh', '/translations');
  await expect(names).toHaveText([area, bun, com]);
  await expect(page.getByRole('tablist', { name: 'Miền' })).toHaveCount(0);
  await expect(page.getByLabel('Tìm khắp cả nước')).toHaveCount(0);
  await expect(page.locator('#content-detail-title')).toHaveText(area);
  await capture(page, info, 'content-staff-area');

  // The Staff can write the text of one of the shops in the area.
  await page.locator('.cb-row-main').filter({ hasText: com }).click();
  await expect(page.locator('#content-detail-title')).toHaveText(com);
  await page.getByLabel('Bài thuyết minh tiếng Việt (bản gốc)').fill('Bài do Ban quản lý khu soạn.');
  await page.getByRole('button', { name: 'Lưu nội dung' }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Đã lưu bản gốc' })).toBeVisible();

  await navigate(page, 'Quản lý Audio', '/audio');
  await expect(names).toHaveText([area, bun, com]);
  await expect(page.getByRole('tablist', { name: 'Miền' })).toHaveCount(0);
  await expect(page.locator('.cb-row-main').filter({ hasText: com }).locator('.cb-badge')).toHaveText('1 thứ tiếng');
  await capture(page, info, 'audio-staff-area');
  await logout(page);
});
