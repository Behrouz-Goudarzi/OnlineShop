import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createMemoryRouter, MemoryRouter, Route, RouterProvider, Routes } from 'react-router-dom';

const listComments = vi.hoisted(() => vi.fn());
const getProduct = vi.hoisted(() => vi.fn());
const resolveProductSlug = vi.hoisted(() => vi.fn());
const listCategories = vi.hoisted(() => vi.fn());
const listStoriesByProduct = vi.hoisted(() => vi.fn());

vi.mock('../api/resources/comments/actions/listComments', () => ({ listComments }));
vi.mock('../api/resources/catalog/actions/getProduct', () => ({ getProduct }));
vi.mock('../api/resources/catalog/actions/resolveProductSlug', () => ({ resolveProductSlug }));
vi.mock('../api/resources/catalog/actions/listCategories', () => ({ listCategories }));
vi.mock('../api/resources/stories/actions/listStoriesByProduct', () => ({ listStoriesByProduct }));
vi.mock('../auth/AuthProvider', () => ({ useAuth: () => ({ isAuthenticated: false }) }));
vi.mock('../state/CartProvider', () => ({ useCart: () => ({ cart: { items: [] }, busy: false, error: null }) }));
vi.mock('../state/WishlistProvider', () => ({ useWishlist: () => ({ has: () => false, toggle: vi.fn() }) }));
vi.mock('../state/CompareProvider', () => ({ useCompare: () => ({ has: () => false, toggle: vi.fn() }) }));
vi.mock('../hooks/useRecentlyViewed', () => ({ rememberProduct: vi.fn() }));
vi.mock('../components/ui/Button', () => ({ Button: ({ children, onClick, disabled, loading }: any) =>
  <button type="button" onClick={onClick} disabled={disabled || loading}>{children}</button> }));
vi.mock('../components/ui/Seo', () => ({ Seo: ({ canonicalPath }: any) => <output data-testid="seo-canonical">{canonicalPath}</output> }));
vi.mock('../components/ui/Breadcrumbs', () => ({ Breadcrumbs: () => null }));
vi.mock('../components/ui/AdBanner', () => ({ AdBanner: () => null }));
vi.mock('../components/ui/ErrorState', () => ({ ErrorState: ({ message, onRetry }: any) =>
  <div role="alert"><span>{message}</span><button onClick={onRetry}>retry</button></div> }));
vi.mock('../components/ui/PageSkeleton', () => ({ PageSkeleton: () => <p>loading</p> }));
vi.mock('../components/shop/ImageGallery', () => ({ ImageGallery: () => null }));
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
    resolveProductSlug.mockReset().mockImplementation((slug: string) => Promise.resolve({
      status: 'ok', product: { productId: slug, name: 'Product', slug }
    }));
    listCategories.mockReset().mockResolvedValue([]);
    listStoriesByProduct.mockReset().mockResolvedValue([]);
    getProduct.mockResolvedValue({
      id: 'product-1', name: 'Product', description: '', available: true, price: 100,
      currency: 'IRR', unit: 'عدد', quantityPolicy: { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 10 },
      images: [], specs: [],
    });
  });
  afterEach(cleanup);

  it('opens a public slug directly and keeps the canonical URL on that slug', async () => {
    resolveProductSlug.mockResolvedValue({
      status: 'ok', product: { productId: '11111111-1111-1111-1111-111111111111', name: 'پسته', slug: 'peste' }
    });
    getProduct.mockResolvedValue({
      id: '11111111-1111-1111-1111-111111111111', slug: 'peste', name: 'پسته', categoryId: '', description: '',
      available: true, price: 100, currency: 'IRR', unit: 'بسته', images: []
    });
    listComments.mockResolvedValue([]);
    const router = createMemoryRouter([{ path: '/products/:productId', element: <ProductDetailsPage /> }], {
      initialEntries: ['/products/peste']
    });
    render(<RouterProvider router={router} />);

    expect(await screen.findByRole('heading', { name: 'پسته' })).toBeTruthy();
    expect(resolveProductSlug).toHaveBeenCalledWith('peste', expect.any(AbortSignal));
    expect(screen.getByTestId('seo-canonical').textContent).toBe('/products/peste');
    expect(router.state.location.pathname).toBe('/products/peste');
  });

  it('redirects a legacy GUID URL to the product slug without changing the product', async () => {
    const legacyId = '11111111-1111-1111-1111-111111111111';
    getProduct.mockResolvedValue({
      id: legacyId, slug: 'peste', name: 'پسته', categoryId: '', description: '', available: true,
      price: 100, currency: 'IRR', unit: 'بسته', images: []
    });
    listComments.mockResolvedValue([]);
    const router = createMemoryRouter([{ path: '/products/:productId', element: <ProductDetailsPage /> }], {
      initialEntries: [`/products/${legacyId}`]
    });
    render(<RouterProvider router={router} />);

    expect(await screen.findByRole('heading', { name: 'پسته' })).toBeTruthy();
    await waitFor(() => expect(router.state.location.pathname).toBe('/products/peste'));
    expect(getProduct).toHaveBeenCalledWith(legacyId, expect.any(AbortSignal));
    await waitFor(() => expect(resolveProductSlug).toHaveBeenCalledWith('peste', expect.any(AbortSignal)));
    expect(screen.getByTestId('seo-canonical').textContent).toBe('/products/peste');
  });

  it('redirects a retired product slug to the canonical slug returned by the catalog', async () => {
    resolveProductSlug.mockResolvedValue({
      status: 'moved', product: { productId: '11111111-1111-1111-1111-111111111111', name: 'پسته', slug: 'peste-jadid' }
    });
    getProduct.mockResolvedValue({
      id: '11111111-1111-1111-1111-111111111111', slug: 'peste-jadid', name: 'پسته', categoryId: '', description: '',
      available: true, price: 100, currency: 'IRR', unit: 'بسته', images: []
    });
    listComments.mockResolvedValue([]);
    const router = createMemoryRouter([{ path: '/products/:productId', element: <ProductDetailsPage /> }], {
      initialEntries: ['/products/peste-ghadimi']
    });
    render(<RouterProvider router={router} />);

    expect(await screen.findByRole('heading', { name: 'پسته' })).toBeTruthy();
    await waitFor(() => expect(router.state.location.pathname).toBe('/products/peste-jadid'));
    expect((await screen.findByTestId('seo-canonical')).textContent).toBe('/products/peste-jadid');
  });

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

  it('keeps the per-kilogram rate separate from the selected-weight amount', async () => {
    getProduct.mockResolvedValue({
      id: 'weighted-product',
      categoryId: 'category-1',
      name: 'کالای وزنی',
      description: '',
      available: true,
      price: 100000,
      pricePerKilogram: 100000,
      currency: 'IRR',
      unit: 'گرم',
      quantityPolicy: { byWeight: true, minimumQuantity: 250, step: 250, maximumQuantity: 2000 },
      images: [],
      specs: []
    });
    listComments.mockResolvedValue([]);
    render(<MemoryRouter initialEntries={['/products/weighted-product']}><Routes>
      <Route path="/products/:productId" element={<ProductDetailsPage />} />
    </Routes></MemoryRouter>);

    expect(await screen.findByRole('heading', { name: 'کالای وزنی' })).toBeTruthy();
    const unitPrice = screen.getByText('قیمت هر کیلوگرم').parentElement;
    if (!unitPrice) throw new Error('The per-kilogram price section was not rendered.');
    expect(within(unitPrice).getByText('۱۰۰٬۰۰۰ ریال', { exact: true })).toBeTruthy();

    const quantityGroup = screen.getByRole('group', { name: 'مقدار سفارش' });
    await waitFor(() => {
      expect(within(quantityGroup).getByLabelText('مقدار سفارش به گرم').textContent).toBe('۲۵۰');
    });
    const selectedAmount = screen.getByText('مبلغ این مقدار').parentElement;
    if (!selectedAmount) throw new Error('The selected-weight amount section was not rendered.');
    expect(within(selectedAmount).getByText('۲۵٬۰۰۰ ریال', { exact: true })).toBeTruthy();

    fireEvent.click(within(quantityGroup).getByRole('button', { name: 'افزایش مقدار' }));

    expect(within(quantityGroup).getByLabelText('مقدار سفارش به گرم').textContent).toBe('۵۰۰');
    expect(await within(selectedAmount).findByText('۵۰٬۰۰۰ ریال', { exact: true })).toBeTruthy();
    expect(within(unitPrice).getByText('۱۰۰٬۰۰۰ ریال', { exact: true })).toBeTruthy();
  });

  it('does not show a late comment response from product A under product B', async () => {
    let resolveA!: (comments: { id: string; productId: string; displayName: string; text: string; createdAt: string; isApproved: boolean }[]) => void;
    let signalA: AbortSignal | undefined;
    const responseA = new Promise<{ id: string; productId: string; displayName: string; text: string; createdAt: string; isApproved: boolean }[]>((resolve) => {
      resolveA = resolve;
    });
    const commentB = {
      id: 'comment-B', productId: 'product-B', displayName: 'مشتری B',
      text: 'نظر مخصوص B', createdAt: new Date().toISOString(), isApproved: true,
    };
    const commentA = {
      id: 'comment-A', productId: 'product-A', displayName: 'مشتری A',
      text: 'نظر مخصوص A', createdAt: new Date().toISOString(), isApproved: true,
    };

    getProduct.mockImplementation((productId: string) => Promise.resolve({
      id: productId, name: productId === 'product-A' ? 'کالای A' : 'کالای B',
      description: '', available: true, price: 100, currency: 'IRR', unit: 'عدد',
      quantityPolicy: { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 10 },
      images: [], specs: [],
    }));
    listComments.mockImplementation((productId: string, signal: AbortSignal) => {
      if (productId === 'product-A') {
        signalA = signal;
        return responseA;
      }
      return Promise.resolve([commentB]);
    });

    const router = createMemoryRouter([{
      path: '/products/:productId',
      element: <ProductDetailsPage />,
    }], { initialEntries: ['/products/product-A'] });
    render(<RouterProvider router={router} />);

    await waitFor(() => expect(listComments).toHaveBeenCalledWith('product-A', expect.any(AbortSignal)));
    expect(signalA).toBeDefined();
    await router.navigate('/products/product-B');
    expect(await screen.findByRole('heading', { name: 'کالای B' })).toBeTruthy();
    await waitFor(() => expect(listComments).toHaveBeenCalledWith('product-B', expect.any(AbortSignal)));
    expect(signalA?.aborted).toBe(true);

    fireEvent.click(screen.getByRole('tab', { name: 'نظر خریداران' }));
    const reviewsPanel = screen.getByRole('tabpanel', { name: 'نظر خریداران' });
    expect(await within(reviewsPanel).findByText('نظر مخصوص B')).toBeTruthy();

    await act(async () => {
      resolveA([commentA]);
      await responseA;
    });

    expect(within(reviewsPanel).getByText('نظر مخصوص B')).toBeTruthy();
    expect(within(reviewsPanel).queryByText('نظر مخصوص A')).toBeNull();
  });
});
