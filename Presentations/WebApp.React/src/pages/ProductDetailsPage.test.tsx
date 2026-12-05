import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';

const listComments = vi.hoisted(() => vi.fn());
const getProduct = vi.hoisted(() => vi.fn());
const listCategories = vi.hoisted(() => vi.fn());
const listStoriesByProduct = vi.hoisted(() => vi.fn());

vi.mock('../api/resources/comments/actions/listComments', () => ({ listComments }));
vi.mock('../api/resources/catalog/actions/getProduct', () => ({ getProduct }));
vi.mock('../api/resources/catalog/actions/listCategories', () => ({ listCategories }));
vi.mock('../api/resources/stories/actions/listStoriesByProduct', () => ({ listStoriesByProduct }));
vi.mock('../auth/AuthProvider', () => ({ useAuth: () => ({ isAuthenticated: false }) }));
vi.mock('../state/CartProvider', () => ({ useCart: () => ({ cart: { items: [] }, busy: false, error: null }) }));
vi.mock('../state/WishlistProvider', () => ({ useWishlist: () => ({ has: () => false, toggle: vi.fn() }) }));
vi.mock('../state/CompareProvider', () => ({ useCompare: () => ({ has: () => false, toggle: vi.fn() }) }));
vi.mock('../hooks/useRecentlyViewed', () => ({ rememberProduct: vi.fn() }));
vi.mock('../components/ui/Button', () => ({ Button: ({ children, onClick, disabled, loading }: any) =>
  <button type="button" onClick={onClick} disabled={disabled || loading}>{children}</button> }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));
vi.mock('../components/ui/Breadcrumbs', () => ({ Breadcrumbs: () => null }));
vi.mock('../components/ui/AdBanner', () => ({ AdBanner: () => null }));
vi.mock('../components/ui/ErrorState', () => ({ ErrorState: ({ message, onRetry }: any) =>
  <div role="alert"><span>{message}</span><button onClick={onRetry}>retry</button></div> }));
vi.mock('../components/ui/PageSkeleton', () => ({ PageSkeleton: () => <p>loading</p> }));
vi.mock('../components/ui/Price', () => ({ Price: () => null }));
vi.mock('../components/shop/ImageGallery', () => ({ ImageGallery: () => null }));
vi.mock('../components/shop/WeightSelector', () => ({ WeightSelector: () => null }));
vi.mock('../components/catalog/BackInStockForm', () => ({ BackInStockForm: () => null }));
vi.mock('../components/catalog/ProductCommentForm', () => ({ ProductCommentForm: () => null }));
vi.mock('../components/story/StoryRail', () => ({ StoryRail: () => null }));
vi.mock('../components/product/RecentlyViewed', () => ({ RecentlyViewed: () => null }));
vi.mock('../components/content/PlacedContent', () => ({ PlacedContent: () => null }));
vi.mock('../icons/Icon', () => ({ Icon: () => null }));

import { ProductDetailsPage } from './ProductDetailsPage';

describe('ProductDetailsPage comment pagination', () => {
  beforeEach(() => {
    listComments.mockReset();
    getProduct.mockReset();
    listCategories.mockReset().mockResolvedValue([]);
    listStoriesByProduct.mockReset().mockResolvedValue([]);
    getProduct.mockResolvedValue({
      id: 'product-1', name: 'Product', description: '', available: true, price: 100,
      currency: 'IRR', unit: 'عدد', quantityPolicy: { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 10 },
      images: [], specs: [],
    });
  });
  afterEach(cleanup);

  it('loads and appends the next page when the customer asks for more comments', async () => {
    const firstPage = Array.from({ length: 20 }, (_, index) => ({
      id: `comment-${index}`, productId: 'product-1', displayName: `Customer ${index}`,
      text: `Comment ${index}`, createdAt: new Date().toISOString(), isApproved: true,
    }));
    listComments.mockResolvedValueOnce(firstPage).mockResolvedValueOnce([{
      id: 'comment-20', productId: 'product-1', displayName: 'Customer 20',
      text: 'Comment 20', createdAt: new Date().toISOString(), isApproved: true,
    }]);

    render(<MemoryRouter initialEntries={['/products/product-1']}><Routes>
      <Route path="/products/:productId" element={<ProductDetailsPage />} />
    </Routes></MemoryRouter>);

    fireEvent.click(await screen.findByRole('tab', { name: 'نظر خریداران' }));
    expect(await screen.findByText('Comment 19')).toBeTruthy();
    fireEvent.click(screen.getByRole('button', { name: 'نظرهای بیشتر' }));

    expect(await screen.findByText('Comment 20')).toBeTruthy();
    expect(listComments).toHaveBeenNthCalledWith(1, 'product-1', expect.any(AbortSignal));
    expect(listComments).toHaveBeenNthCalledWith(2, 'product-1', undefined, 20, 20);
    await waitFor(() => expect(screen.getAllByRole('listitem')).toHaveLength(21));
  });

  it('renders the explicit unit price in the customer FAQ with the configured fallback', async () => {
    const weightPolicy = { byWeight: true, minimumQuantity: 100, step: 100, maximumQuantity: 5000 };
    const countPolicy = { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 20 };
    const fixtures = [
      { name: 'پسته', unit: 'گرم', price: 100000, pricePerKilogram: 245000, quantityPolicy: weightPolicy, expected: 'قیمت هر کیلوگرم ۲۴۵٬۰۰۰ ریال است و مبلغ نهایی بر اساس وزن انتخابی محاسبه می‌شود.' },
      { name: 'لوبیا', unit: 'گرم', price: 180000, pricePerKilogram: null, quantityPolicy: weightPolicy, expected: 'قیمت هر کیلوگرم ۱۸۰٬۰۰۰ ریال است و مبلغ نهایی بر اساس وزن انتخابی محاسبه می‌شود.' },
      { name: 'خرما', unit: 'بسته', price: 11000, pricePerUnit: 14500, quantityPolicy: countPolicy, expected: 'قیمت هر بسته ۱۴٬۵۰۰ ریال است.' },
      { name: 'نخود', unit: 'بسته', price: 9200, quantityPolicy: countPolicy, expected: 'قیمت هر بسته ۹٬۲۰۰ ریال است.' }
    ];

    for (const [index, fixture] of fixtures.entries()) {
      listComments.mockResolvedValue([]);
      const { expected, ...product } = fixture;
      getProduct.mockReset().mockResolvedValue({
        id: `faq-product-${index}`, categoryId: 'category-1', description: '', available: true,
        currency: 'IRR', imageUrl: '', images: [], specs: [], ...product
      });
      render(<MemoryRouter initialEntries={[`/products/faq-product-${index}`]}><Routes>
        <Route path="/products/:productId" element={<ProductDetailsPage />} />
      </Routes></MemoryRouter>);

      const summary = await screen.findByText(`قیمت ${fixture.name} چقدر است؟`, { exact: true });
      fireEvent.click(summary);
      expect(await screen.findByText(expected, { exact: true })).toBeTruthy();
      cleanup();
    }
  });
});
