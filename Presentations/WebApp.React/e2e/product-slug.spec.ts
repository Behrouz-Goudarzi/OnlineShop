import { expect, test, type Page } from '@playwright/test';

const productId = '11111111-1111-1111-1111-111111111111';
const productSlug = 'public-beras';
const productName = 'برنج تازه';
const product = {
  id: productId,
  slug: productSlug,
  name: productName,
  categoryId: 'rice',
  unit: 'بسته',
  price: 125000,
  currency: 'IRR',
  imageUrl: '',
  description: 'برنج برای آزمون مسیر خوانا.',
  available: true,
  stockQuantity: 12,
  quantityPolicy: { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 12 },
  images: []
};

async function mockCatalog(page: Page) {
  await page.route('https://localhost:7126/api/**', async (route) => {
    const url = new URL(route.request().url());
    const json = (body: unknown) => route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(body) });

    if (url.pathname === '/api/catalog/products/by-slug/public-beras') {
      return json({ status: 'ok', product: { productId, name: productName, slug: productSlug } });
    }
    if (url.pathname === `/api/catalog/products/${productId}`) return json(product);
    if (url.pathname === '/api/catalog/products') return json({ items: [product], totalCount: 1, page: 1, pageSize: 12 });
    if (url.pathname === '/api/catalog/categories') return json([]);
    if (url.pathname === `/api/products/${productId}/comments`) return json([]);
    if (url.pathname === `/api/stories/by-product/${productId}`) return json([]);
    if (url.pathname === '/api/cart') return json({ items: [], subtotal: 0, deliveryFee: 0, discount: 0, total: 0, currency: 'IRR' });
    return json({});
  });
}

test('search result opens by slug, survives direct refresh, and uses a slug canonical', async ({ page }) => {
  await mockCatalog(page);
  await page.goto('/search');

  const productLink = page.getByRole('link', { name: productName }).first();
  await expect(productLink).toHaveAttribute('href', `/products/${productSlug}`);
  await productLink.click();
  await expect(page).toHaveURL(`/products/${productSlug}`);
  await expect(page.getByRole('heading', { name: productName, exact: true })).toBeVisible();
  await expect(page.locator('link[rel="canonical"]')).toHaveAttribute('href', new RegExp(`/products/${productSlug}$`));

  await page.reload();
  await expect(page).toHaveURL(`/products/${productSlug}`);
  await expect(page.getByRole('heading', { name: productName, exact: true })).toBeVisible();
});

test('legacy GUID product links still load and replace themselves with the canonical slug', async ({ page }) => {
  await mockCatalog(page);
  await page.goto(`/products/${productId}`);

  await expect(page.getByRole('heading', { name: productName, exact: true })).toBeVisible();
  await expect(page).toHaveURL(`/products/${productSlug}`);
  await expect(page.locator('link[rel="canonical"]')).toHaveAttribute('href', new RegExp(`/products/${productSlug}$`));
});
