import { expect, test } from '@playwright/test';

const viewports = [
  { width: 360, height: 740 },
  { width: 412, height: 915 },
  { width: 768, height: 1024 },
  { width: 1280, height: 800 },
];

const routes = [
  '/',
  '/search',
  '/products/11111111-1111-1111-1111-111111111111',
  '/cart',
  '/checkout',
  '/account',
];

for (const viewport of viewports) {
  for (const route of routes) {
    test(`${route} has no horizontal page overflow at ${viewport.width}x${viewport.height}`, async ({ page }) => {
      await page.setViewportSize(viewport);
      await page.goto(route, { waitUntil: 'domcontentloaded' });

      if (route === '/checkout' || route === '/account') {
        // These routes require an authenticated session; their existing logged-out behavior is
        // to return to login, which is the page whose viewport is checked here.
        await expect(page).toHaveURL(/\/login(?:\?|$)/);
      } else {
        await expect(page.locator('.storefront')).toBeVisible();
      }
      await expect(page.locator('.site-header')).toBeVisible();

      await expect.poll(
        () => page.evaluate(() => Math.max(document.documentElement.scrollWidth, document.body.scrollWidth) <= window.innerWidth),
        { message: `page should fit the ${viewport.width}px viewport` },
      ).toBe(true);
    });
  }
}
