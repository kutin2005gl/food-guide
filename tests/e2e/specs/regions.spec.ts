import { randomUUID } from 'node:crypto';
import { DatabaseSync } from 'node:sqlite';
import { capture, expect, login, openLogin, test, waitForPoiPageAfterLogin } from './fixtures';
import { seedPois } from './review-seed';

test('Điểm đến: lọc theo miền, tỉnh, tìm khắp cả nước và phân trang @flow', async ({ page }, info) => {
  // Retries and repeats share one database, so every attempt gets its own names.
  const tag = `${info.project.name} ${info.repeatEachIndex}.${info.retry}`;
  const hanoiApproved = `Phố bia Hà Nội (${tag})`;
  const hanoiPending = `Chợ Hà Nội chờ duyệt (${tag})`;
  const canTho = `Chợ nổi Cần Thơ (${tag})`;
  const caoBang = (n: number) => `Quán Cao Bằng ${String(n).padStart(2, '0')} (${tag})`;
  seedPois([
    { name: hanoiApproved, province: 'Thành phố Hà Nội', latitude: 21.0345, longitude: 105.8521, address: 'Phố Tạ Hiện', verified: true },
    { name: hanoiPending, province: 'Thành phố Hà Nội', category: 'cho', latitude: 21.0285, longitude: 105.8542, address: 'Phố Hàng Buồm' },
    { name: canTho, province: 'Thành phố Cần Thơ', category: 'cho', latitude: 10.0452, longitude: 105.7469, address: 'Bến Ninh Kiều', verified: true },
    ...Array.from({ length: 25 }, (_, i) => ({
      name: caoBang(i + 1), province: 'Tỉnh Cao Bằng', latitude: 22.6657 + i / 1000, longitude: 106.2522, verified: true,
    })),
  ]);

  await login(page);
  const names = page.locator('.poi-row-name');
  const tabs = page.getByRole('tablist', { name: 'Miền' });
  const nationwide = tabs.getByRole('tab', { name: /^Toàn quốc/ });
  await expect(nationwide).toHaveAttribute('aria-selected', 'true');
  await capture(page, info, 'regions-nationwide');

  // Region tab narrows the province cards, a card narrows the list.
  const south = tabs.getByRole('tab', { name: /^Miền Nam/ });
  await south.click();
  await expect(south).toHaveAttribute('aria-selected', 'true');
  await expect(page).toHaveURL(/mien=nam/);
  const cardPanel = page.getByRole('tabpanel');
  await expect(cardPanel.getByRole('button', { name: /^Hà Nội/ })).toHaveCount(0);
  const canThoCard = cardPanel.getByRole('button', { name: /^Cần Thơ/ });
  await expect(canThoCard).toHaveAttribute('aria-pressed', 'false');
  await canThoCard.click();
  await expect(canThoCard).toHaveAttribute('aria-pressed', 'true');
  await expect(page).toHaveURL(/tinh=can-tho/);
  await expect(page.getByRole('heading', { name: /^Cần Thơ · \d+ khu · \d+ quán$/ })).toBeVisible();
  await expect(names.filter({ hasText: canTho })).toHaveCount(1);
  await expect(names.filter({ hasText: hanoiApproved })).toHaveCount(0);
  await capture(page, info, 'regions-province');

  // The selection lives in the query string: following an in-app link to another selection and back restores it.
  // (The login session is per circuit, so a full reload would go back to the login page.)
  const follow = (href: string) => page.evaluate(path => {
    const link = document.createElement('a');
    link.href = path;
    document.body.append(link);
    link.click();
    link.remove();
  }, href);
  await follow('/pois?mien=trung');
  await expect(tabs.getByRole('tab', { name: /^Miền Trung/ })).toHaveAttribute('aria-selected', 'true');
  await expect(page.getByRole('heading', { name: /^Miền Trung · \d+ khu · \d+ quán$/ })).toBeVisible();
  await follow('/pois?mien=nam&tinh=can-tho');
  await expect(south).toHaveAttribute('aria-selected', 'true');
  await expect(canThoCard).toHaveAttribute('aria-pressed', 'true');
  await expect(names.filter({ hasText: canTho })).toHaveCount(1);

  // Search ignores the selected province and diacritics, and searches the whole country.
  const search = page.getByLabel('Tìm khắp cả nước');
  await search.fill(hanoiApproved.normalize('NFD').replace(/\p{M}/gu, '').replace(/đ/g, 'd').toLowerCase());
  await expect(names.filter({ hasText: hanoiApproved })).toHaveCount(1);
  await expect(names.filter({ hasText: canTho })).toHaveCount(0);
  await expect(page.getByRole('heading', { name: /^Kết quả cho/ })).toBeVisible();
  await search.fill('');
  await expect(names.filter({ hasText: canTho })).toHaveCount(1);

  // Status chips and "Bỏ chọn tỉnh".
  await page.getByRole('button', { name: 'Bỏ chọn tỉnh' }).click();
  await expect(canThoCard).toHaveAttribute('aria-pressed', 'false');
  await tabs.getByRole('tab', { name: /^Miền Bắc/ }).click();
  await cardPanel.getByRole('button', { name: /^Hà Nội/ }).click();
  const filters = page.getByRole('group', { name: 'Lọc' });
  await expect(names.filter({ hasText: hanoiApproved })).toHaveCount(1);
  await expect(names.filter({ hasText: hanoiPending })).toHaveCount(1);
  await filters.getByRole('button', { name: 'Chờ duyệt', exact: true }).click();
  await expect(filters.getByRole('button', { name: 'Chờ duyệt', exact: true })).toHaveAttribute('aria-pressed', 'true');
  await expect(names.filter({ hasText: hanoiPending })).toHaveCount(1);
  await expect(names.filter({ hasText: hanoiApproved })).toHaveCount(0);
  await filters.getByRole('button', { name: 'Chợ', exact: true }).click();
  await expect(names.filter({ hasText: hanoiPending })).toHaveCount(1);
  await filters.getByRole('button', { name: 'Tất cả', exact: true }).click();
  await filters.getByRole('button', { name: 'Chợ', exact: true }).click();

  // 20 rows first, then "Xem thêm".
  await cardPanel.getByRole('button', { name: /^Hà Nội/ }).click();
  await cardPanel.getByRole('button', { name: /^Cao Bằng/ }).click();
  await expect(names).toHaveCount(20);
  // The other project seeds Cao Bằng in parallel, so only check that paging adds rows,
  // then find this attempt's 25th row through search instead of paging to the end.
  const more = page.getByRole('button', { name: 'Xem thêm' });
  await more.click();
  await expect.poll(() => names.count()).toBeGreaterThan(20);
  await search.fill(caoBang(25));
  await expect(names.filter({ hasText: caoBang(25) })).toHaveCount(1);
  await search.fill('');
  await capture(page, info, 'regions-paging');
});

test('Điểm đến: Staff không thấy thanh miền @flow', async ({ page, request }, info) => {
  const api = process.env.E2E_PROXY_URL!;
  const adminLogin = await request.post(`${api}/api/Auth/login`, {
    data: { username: process.env.E2E_USERNAME, password: process.env.E2E_PASSWORD },
  });
  await expect(adminLogin).toBeOK();
  const { token } = await adminLogin.json();
  const headers = { Authorization: `Bearer ${token}` };
  const name = `Quầy Staff vùng miền (${info.project.name} ${info.repeatEachIndex}.${info.retry})`;
  const createPoi = await request.post(`${api}/api/Poi`, {
    headers, data: { name, description: 'Quầy được gán cho Staff', latitude: 10.7598, longitude: 106.7049, radiusMeters: 45 },
  });
  await expect(createPoi).toBeOK();
  const { id: poiId } = await createPoi.json();
  const username = `e2e-staff-${randomUUID()}`;
  const password = randomUUID();
  await expect(await request.post(`${api}/api/Auth/register`, {
    headers, data: { username, password, fullName: 'Nhân viên kiểm thử', role: 'Staff', poiId },
  })).toBeOK();

  await openLogin(page);
  await page.getByLabel('Tài khoản', { exact: true }).fill(username);
  await page.getByLabel('Mật khẩu', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
  await waitForPoiPageAfterLogin(page);

  await expect(page.locator('.poi-row-name')).toHaveText([name]);
  await expect(page.getByRole('tablist', { name: 'Miền' })).toHaveCount(0);
  await expect(page.getByRole('tab')).toHaveCount(0);
  await expect(page.getByLabel('Tìm khắp cả nước')).toHaveCount(0);
  await capture(page, info, 'regions-staff');
});

test('Điểm đến: khu chứa quán — mở khu, tìm quán, thêm quán và xóa khu còn quán @flow', async ({ page, request }, info) => {
  const tag = `${info.project.name} ${info.repeatEachIndex}.${info.retry}`;
  const area = `Phố Lào Cai ${tag}`;
  const shopA = `Quán sen ${tag}`;
  const shopB = `Quán lau ${tag}`;
  const newShop = `Quán mới ${tag}`;
  seedPois([
    { name: area, province: 'Lào Cai', category: 'pho_am_thuc', latitude: 22.4856, longitude: 103.9707, address: 'Đường Hoàng Liên', verified: true },
    { name: shopA, province: 'Lào Cai', parent: area, latitude: 22.4858, longitude: 103.9709, address: '1 Hoàng Liên', verified: true },
    { name: shopB, province: 'Lào Cai', parent: area, latitude: 22.4854, longitude: 103.9705, address: '2 Hoàng Liên', verified: true },
  ]);

  await login(page);
  const follow = (href: string) => page.evaluate(path => {
    const link = document.createElement('a');
    link.href = path;
    document.body.append(link);
    link.click();
    link.remove();
  }, href);
  const rowOf = (name: string) => page.locator('.poi-row').filter({ has: page.locator('.poi-row-name', { hasText: name }) });
  const names = page.locator('.poi-row-name');

  // The list shows areas only; shops stay folded until the area is opened.
  await follow('/pois?mien=bac&tinh=lao-cai');
  await expect(names.filter({ hasText: area })).toHaveCount(1);
  await expect(names.filter({ hasText: shopA })).toHaveCount(0);
  const toggle = page.getByRole('button', { name: `Mở các quán của ${area}`, exact: true });
  await expect(toggle).toHaveAttribute('aria-expanded', 'false');
  await expect(rowOf(area)).toContainText('2 quán');
  await capture(page, info, 'areas-collapsed');
  await toggle.click();
  const folded = page.getByRole('button', { name: `Thu gọn các quán của ${area}`, exact: true });
  await expect(folded).toHaveAttribute('aria-expanded', 'true');
  await expect(names.filter({ hasText: shopA })).toHaveCount(1);
  await expect(names.filter({ hasText: shopB })).toHaveCount(1);
  await expect(page.locator('.poi-row.is-child').filter({ hasText: tag })).toHaveCount(2);
  await capture(page, info, 'areas-expanded');
  await folded.click();
  await expect(names.filter({ hasText: shopA })).toHaveCount(0);

  // Searching a shop shows it under its area, with the area open.
  const search = page.getByLabel('Tìm khắp cả nước');
  await search.fill(shopB);
  await expect(names.filter({ hasText: shopB })).toHaveCount(1);
  await expect(names.filter({ hasText: area })).toHaveCount(1);
  await expect(names.filter({ hasText: shopA })).toHaveCount(0);
  await expect(page.getByRole('button', { name: `Thu gọn các quán của ${area}`, exact: true })).toHaveAttribute('aria-expanded', 'true');
  await capture(page, info, 'areas-search-shop');
  await search.fill('');

  // Create a shop through the form: the province comes from the area.
  await follow('/pois?mien=bac&tinh=lao-cai');
  await page.getByRole('button', { name: 'Thêm quán', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Thêm quán', exact: true })).toBeVisible();
  await expect(page.getByLabel('Tỉnh/thành')).toHaveCount(0);
  await page.getByLabel('Tên quán').fill(newShop);
  await page.getByLabel('Thuộc khu').selectOption({ label: area });
  await page.getByLabel('Địa chỉ').fill('3 Hoàng Liên');
  await page.getByLabel('Mô tả ngắn').fill('Quán thêm qua giao diện');
  await page.getByLabel('Vĩ độ').fill('22.4860');
  await page.getByLabel('Kinh độ').fill('103.9711');
  await page.getByLabel('Bán kính kích hoạt (m)').fill('20');
  await capture(page, info, 'areas-shop-form');
  await page.getByRole('button', { name: 'Lưu quán' }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Đã thêm quán mới.' })).toBeVisible();
  await expect(names.filter({ hasText: newShop })).toHaveCount(1);
  await expect(rowOf(area)).toContainText('3 quán');

  const api = process.env.E2E_PROXY_URL!;
  const adminLogin = await request.post(`${api}/api/Auth/login`, {
    data: { username: process.env.E2E_USERNAME, password: process.env.E2E_PASSWORD },
  });
  await expect(adminLogin).toBeOK();
  const { token } = await adminLogin.json();
  const pois = await (await request.get(`${api}/api/Poi`, { headers: { Authorization: `Bearer ${token}` } })).json();
  const saved = pois.find((poi: { name: string }) => poi.name === newShop);
  expect(saved).toMatchObject({ province: 'Lào Cai', parentName: area, address: '3 Hoàng Liên' });
  expect(pois.find((poi: { name: string }) => poi.name === area)).toMatchObject({ childCount: 3 });

  // The API refuses to delete an area that still has shops, and the page shows why.
  await page.getByRole('button', { name: `Thao tác cho ${area}`, exact: true }).click();
  await page.getByRole('button', { name: `Xóa ${area}`, exact: true }).click();
  await expect(page.getByRole('alert').filter({ hasText: 'Khu còn 3 quán, hãy chuyển hoặc xóa quán trước.' })).toBeVisible();
  await expect(names.filter({ hasText: area })).toHaveCount(1);
});

test('Điểm đến: quán chưa gán khu vẫn hiện với nhãn "Chưa gán khu" @flow', async ({ page }, info) => {
  const tag = `${info.project.name} ${info.repeatEachIndex}.${info.retry}`;
  const orphan = `Quán lẻ Ninh Bình ${tag}`;
  seedPois([{ name: orphan, province: 'Ninh Bình', latitude: 20.2506, longitude: 105.9745, verified: true }]);
  // seedPois gives a default category; clear it to mimic an old shop that never got a parent.
  const db = new DatabaseSync(process.env.E2E_DB!);
  try {
    db.exec('PRAGMA busy_timeout = 5000');
    db.prepare('UPDATE Pois SET Category = NULL WHERE Name = ?').run(orphan);
  } finally {
    db.close();
  }

  await login(page);
  await page.getByLabel('Tìm khắp cả nước').fill(orphan);
  const row = page.locator('.poi-row').filter({ has: page.locator('.poi-row-name', { hasText: orphan }) });
  await expect(row).toHaveCount(1);
  await expect(row).toContainText('Chưa gán khu');
  await expect(row.getByRole('button', { name: /các quán của/ })).toHaveCount(0);
});
