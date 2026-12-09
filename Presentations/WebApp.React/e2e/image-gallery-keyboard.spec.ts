import { expect, test } from '@playwright/test';

test('selects and announces a product image using only the keyboard', async ({ page }) => {
  const productId = '11111111-1111-1111-1111-111111111111';
  await page.route('https://localhost:7126/api/**', async (route) => {
    const { pathname } = new URL(route.request().url());
    if (pathname.endsWith(`/api/catalog/products/${productId}`)) {
      await route.fulfill({
        contentType: 'application/json',
        body: JSON.stringify({
          id: productId,
          categoryId: 'category-1',
          name: 'کالای آزمون گالری',
          unit: 'عدد',
          price: 1000,
          currency: 'IRR',
          imageUrl: 'data:image/svg+xml,%3Csvg xmlns="http://www.w3.org/2000/svg"/%3E',
          description: '',
          available: true,
          images: [
            {
              id: 'front',
              url: 'data:image/svg+xml,%3Csvg xmlns="http://www.w3.org/2000/svg"/%3E',
              alternativeText: 'نمای روبه‌رو',
              displayOrder: 0,
              isDefault: true,
            },
            {
              id: 'side',
              url: 'data:image/svg+xml,%3Csvg xmlns="http://www.w3.org/2000/svg"/%3E',
              alternativeText: 'نمای کناری',
              displayOrder: 1,
              isDefault: false,
            },
          ],
          specs: [],
        }),
      });
      return;
    }

    if (pathname.endsWith('/api/cart')) {
      await route.fulfill({
        contentType: 'application/json',
        body: JSON.stringify({ items: [], subtotal: 0, deliveryFee: 0, discount: 0, total: 0, currency: 'IRR' }),
      });
      return;
    }

    await route.fulfill({ contentType: 'application/json', body: '[]' });
  });

  await page.goto(`/products/${productId}`);
  await expect(page.getByRole('heading', { name: 'کالای آزمون گالری', exact: true })).toBeVisible();

  const gallery = page.getByRole('group', { name: 'تصاویر کالای آزمون گالری' });
  const thumbnails = page.getByRole('group', { name: 'انتخاب تصویر محصول' });
  const firstThumbnail = thumbnails.getByRole('button', { name: 'نمایش تصویر 1: نمای روبه‌رو' });
  const secondThumbnail = thumbnails.getByRole('button', { name: 'نمایش تصویر 2: نمای کناری' });

  await expect(firstThumbnail).toHaveAttribute('aria-current', 'true');
  await expect(secondThumbnail).toHaveAttribute('aria-current', 'false');

  // Use browser Tab navigation to reach the gallery frame; do not focus it programmatically.
  for (let step = 0; step < 50; step += 1) {
    if (await gallery.evaluate((element) => element === document.activeElement)) break;
    await page.keyboard.press('Tab');
  }
  await expect(gallery).toBeFocused();
  await page.keyboard.press('ArrowRight');

  await expect(page.locator('.product-detail-media img[alt="نمای کناری"]')).toHaveCSS('opacity', '1');
  await expect(firstThumbnail).toHaveAttribute('aria-current', 'false');
  await expect(secondThumbnail).toHaveAttribute('aria-current', 'true');
});
