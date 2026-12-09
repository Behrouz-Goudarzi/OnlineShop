import { expect, test, type Page } from '@playwright/test';
import { mkdir } from 'node:fs/promises';
import path from 'node:path';

const apiOrigin = 'https://localhost:7126';
const adminOrigin = process.env.PHASE1_ADMIN_ORIGIN ?? 'http://127.0.0.1:5174';
const viewports = [
  { width: 360, height: 740 },
  { width: 390, height: 844 },
  { width: 768, height: 1024 },
  { width: 1280, height: 800 }
];

async function mockBackOffice(page: Page) {
  const category = {
    id: 'category-mobile-test', name: 'دسته آزمایشی', slug: 'mobile-test', icon: 'leaf',
    imageUrl: null, imageAlternativeText: null, description: null, parentId: null,
    displayOrder: 0, isActive: true
  };
  let categories = [category];
  let salesPosted = 0;

  await page.addInitScript(() => localStorage.setItem('onlineshop.backoffice.session', JSON.stringify({
    refreshToken: 'test-refresh-token-with-more-than-forty-characters-0001', expiresAt: null
  })));
  await page.route(`${apiOrigin}/api/**`, async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const json = (body: unknown, status = 200) => route.fulfill({
      status, contentType: 'application/json', body: JSON.stringify(body)
    });

    if (url.pathname === '/api/auth/refresh') return json({
      accessToken: 'mock-access-token', refreshToken: 'test-refresh-token-with-more-than-forty-characters-0002',
      expiresAt: '2027-01-01T00:00:00Z'
    });
    if (url.pathname === '/api/auth/me') return json({
      id: 'mock-admin', email: 'admin@example.invalid', name: 'Test Admin', displayName: 'Test Admin', roles: ['Admin']
    });
    if (url.pathname === '/api/admin/catalog/categories' && request.method() === 'GET') return json(categories);
    if (url.pathname === '/api/catalog/categories' && request.method() === 'POST') {
      categories = [...categories, { ...category, ...request.postDataJSON(), id: 'category-created-test' }];
      return json({}, 201);
    }
    if (url.pathname === '/api/pos/terminals') return json([{ id: 'terminal-1', code: 'T-1', name: 'Test terminal', isActive: true }]);
    if (url.pathname === '/api/pos/shifts/open') return json({
      id: 'shift-1', terminalId: 'terminal-1', openingCash: 0, expectedCash: 0, openedAt: '2026-12-10T08:00:00Z'
    });
    if (url.pathname === '/api/pos/shifts/shift-1/held-baskets') return json([]);
    if (url.pathname === '/api/catalog/barcodes/sku-test') return json({
      productId: 'product-1', name: 'کالای آزمایشی', sku: 'sku-test', barcode: 'sku-test',
      salesUnit: 'Piece', pricePerUnit: 1000, minimumQuantity: 1, orderIncrement: 1
    });
    if (url.pathname === '/api/pos/sales/quote') {
      const lines = request.postDataJSON() as Array<{ productId: string; quantity: number }>;
      const quantity = lines[0]?.quantity ?? 1;
      return json({ total: quantity * 1000, currency: 'IRR', lines: [] });
    }
    if (url.pathname === '/api/pos/sales' && request.method() === 'POST') {
      salesPosted += 1;
      return json({ error: 'Sale submission is blocked in this visual test.' }, 403);
    }
    return json([]);
  });
  return { salesPosted: () => salesPosted };
}

async function expectNoHorizontalPageOverflow(page: Page) {
  if (page.viewportSize()!.width <= 900) {
    const sidebar = page.locator('aside[aria-label]');
    await expect(sidebar).toHaveAttribute('aria-hidden', 'true');
    await expect.poll(() => sidebar.evaluate((element) => {
      const rect = element.getBoundingClientRect();
      return rect.left >= window.innerWidth || rect.right <= 0;
    })).toBe(true);
  }

  const sizes = await page.evaluate(() => ({
    width: window.innerWidth,
    scrollWidth: document.documentElement.scrollWidth,
    overflowing: Array.from(document.querySelectorAll<HTMLElement>('*'))
      .filter((element) => element.getBoundingClientRect().right > window.innerWidth + 1)
      .slice(0, 8)
      .map((element) => ({ tag: element.tagName, className: String(element.className), right: element.getBoundingClientRect().right }))
  }));
  expect(sizes.scrollWidth, `page overflow at ${sizes.width}px: ${JSON.stringify(sizes.overflowing)}`).toBeLessThanOrEqual(sizes.width);
}

test('admin categories and POS stay usable across mobile, tablet, and desktop widths', async ({ page }) => {
  const api = await mockBackOffice(page);
  const phase = process.env.PHASE1_EVIDENCE_PHASE ?? 'after';
  const evidenceDirectory = path.resolve(process.cwd(), 'visual-evidence', phase);
  await mkdir(evidenceDirectory, { recursive: true });

  await page.setViewportSize(viewports[0]!);
  await page.goto(`${adminOrigin}/catalog/categories`);
  await expect(page.getByRole('heading', { name: 'دسته‌بندی‌ها' })).toBeVisible();
  await page.getByRole('button', { name: 'دستهٔ تازه' }).click();
  await page.getByLabel('نام', { exact: true }).fill('کالای نمایشی');
  await page.getByLabel('نشانی', { exact: true }).fill('demo-category');
  await page.getByRole('button', { name: 'ذخیره' }).click();
  await expect(page.getByText('کالای نمایشی')).toBeVisible();

  for (const viewport of viewports) {
    await page.setViewportSize(viewport);
    if (phase !== 'before') await expectNoHorizontalPageOverflow(page);
    await page.screenshot({
      path: path.join(evidenceDirectory, `admin-categories-${viewport.width}x${viewport.height}.png`),
      fullPage: false
    });
  }

  await page.goto(`${adminOrigin}/pos`);
  const barcode = page.getByLabel('اسکن بارکد کالا');
  await expect(barcode).toBeVisible();
  await barcode.fill('sku-test');
  await barcode.press('Enter');
  await expect(page.getByText('کالای آزمایشی')).toBeVisible();
  await page.getByRole('button', { name: 'افزودن به سبد' }).click();
  const quantity = page.locator('input[type="number"]');
  await quantity.fill('2');
  const submitSale = page.getByRole('button', { name: 'ثبت فروش' });
  await expect(submitSale).toBeVisible();
  await expect(submitSale).toBeEnabled();

  for (const viewport of viewports) {
    await page.setViewportSize(viewport);
    if (phase !== 'before') await expectNoHorizontalPageOverflow(page);
    await page.screenshot({
      path: path.join(evidenceDirectory, `admin-pos-${viewport.width}x${viewport.height}.png`),
      fullPage: false
    });
  }
  expect(api.salesPosted()).toBe(0);
});
