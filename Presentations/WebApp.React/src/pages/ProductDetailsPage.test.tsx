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
});
