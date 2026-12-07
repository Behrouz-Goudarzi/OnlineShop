import { act, cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { createMemoryRouter, RouterProvider } from 'react-router-dom';
import type { Product } from '../api/types';
import { HomePage } from './HomePage';
import { AuthProvider } from '../auth/AuthProvider';
import { SiteProvider } from '../state/SiteProvider';
import { CartProvider } from '../state/CartProvider';
import { WishlistProvider } from '../state/WishlistProvider';
import { CompareProvider } from '../state/CompareProvider';
import { ToastProvider } from '../components/ui/ToastProvider';
import { StoryViewerProvider } from '../components/story/StoryViewerProvider';

function deferred<T>() {
  let reject!: (reason?: unknown) => void;
  const promise = new Promise<T>((_resolve, rejectPromise) => {
    reject = rejectPromise;
  });
  return { promise, reject };
}

function jsonResponse(value: unknown): Response {
  return new Response(JSON.stringify(value), {
    status: 200,
    headers: { 'Content-Type': 'application/json' }
  });
}

describe('HomePage stories and product independence', () => {
  afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
  });

  it('keeps the product link available while stories load and after their request fails', async () => {
    const product = {
      id: 'product-home',
      name: 'Product without discount',
      categoryId: 'category-home',
      unit: 'package',
      price: 1000,
      currency: 'IRR',
      imageUrl: '',
      description: '',
      available: true
    } satisfies Product;
    const storiesResponse = deferred<Response>();
    const fetchMock = vi.fn<typeof fetch>(async (input) => {
      const requestUrl = typeof input === 'string' ? input : input instanceof URL ? input.href : input.url;
      const { pathname } = new URL(requestUrl, 'http://localhost');
      if (pathname === '/api/catalog/products') return jsonResponse({ items: [product], totalCount: 1 });
      if (pathname === '/api/stories') return storiesResponse.promise;
      if (pathname.startsWith('/api/stories/by-product/')) return jsonResponse([]);
      if (pathname === '/api/cart') {
        return jsonResponse({ items: [], subtotal: 0, deliveryFee: 0, discount: 0, total: 0, currency: 'TOM' });
      }
      return jsonResponse([]);
    });
    const countProductRequests = () => fetchMock.mock.calls.filter(([input]) => {
      const requestUrl = typeof input === 'string' ? input : input instanceof URL ? input.href : input.url;
      return new URL(requestUrl, 'http://localhost').pathname === '/api/catalog/products';
    }).length;
    vi.stubGlobal('fetch', fetchMock);
    const router = createMemoryRouter([
      {
        path: '/',
        element: (
          <SiteProvider>
            <AuthProvider>
              <CartProvider>
                <WishlistProvider>
                  <CompareProvider>
                    <ToastProvider>
                      <StoryViewerProvider><HomePage /></StoryViewerProvider>
                    </ToastProvider>
                  </CompareProvider>
                </WishlistProvider>
              </CartProvider>
            </AuthProvider>
          </SiteProvider>
        )
      }
    ], { initialEntries: ['/'] });
    render(<RouterProvider router={router} />);

    const newProducts = screen.getByRole('heading', { name: 'تازه‌های فروشگاه' }).closest('section');
    if (!newProducts) throw new Error('The latest-products section was not rendered.');
    const productLinks = await within(newProducts).findAllByRole('link', { name: 'Product without discount' });
    expect(productLinks.length).toBeGreaterThan(0);
    expect(productLinks.every((link) => link.getAttribute('href') === '/products/product-home')).toBe(true);
    expect(countProductRequests()).toBe(1);

    await act(async () => {
      storiesResponse.reject(new Error('stories unavailable'));
      await Promise.resolve();
    });

    const survivingLinks = within(newProducts).getAllByRole('link', { name: 'Product without discount' });
    expect(survivingLinks.length).toBeGreaterThan(0);
    expect(survivingLinks.every((link) => link.getAttribute('href') === '/products/product-home')).toBe(true);
    expect(within(newProducts).queryByText('هنوز محصولی منتشر نشده است.')).toBeNull();
    expect(within(newProducts).queryByRole('alert')).toBeNull();
    expect(countProductRequests()).toBe(1);
  });
});
