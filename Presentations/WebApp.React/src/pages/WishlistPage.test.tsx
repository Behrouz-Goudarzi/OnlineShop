import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import type { Product } from '../api/types';
import { useWishlist } from '../state/WishlistProvider';
import { WishlistPage } from './WishlistPage';

vi.mock('../state/WishlistProvider', () => ({ useWishlist: vi.fn() }));
vi.mock('../hooks/useProductStories', () => ({ useProductStories: () => [] }));
vi.mock('../state/CartProvider', () => ({
  useCart: vi.fn(() => ({
    add: vi.fn(),
    busy: false,
    cart: { items: [] },
    setQuantity: vi.fn(),
    remove: vi.fn()
  }))
}));
vi.mock('../components/story/StoryViewerProvider', () => ({
  useStoryViewer: vi.fn(() => ({ activeSlug: null, open: vi.fn(), close: vi.fn() }))
}));
vi.mock('../state/CompareProvider', () => ({
  useCompare: vi.fn(() => ({
    ids: [],
    has: vi.fn(() => false),
    toggle: vi.fn(),
    remove: vi.fn(),
    clear: vi.fn()
  }))
}));
vi.mock('../components/ui/ToastProvider', () => ({ useToast: vi.fn(() => ({ push: vi.fn() })) }));

const useWishlistMock = vi.mocked(useWishlist);

function renderWishlist() {
  return render(
    <MemoryRouter>
      <WishlistPage />
    </MemoryRouter>
  );
}

describe('Storefront WishlistPage', () => {
  beforeEach(() => {
    const ids = new Set<string>();
    const emptyWishlist = {
      ids,
      products: [],
      loading: false,
      error: null,
      has: (productId: string) => ids.has(productId),
      toggle: vi.fn(async (_productId: string) => {}),
      reload: vi.fn(async () => {})
    } satisfies ReturnType<typeof useWishlist>;

    useWishlistMock.mockReturnValue(emptyWishlist);
  });

  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('shows the empty wishlist message when no products are saved', () => {
    renderWishlist();

    expect(screen.getByText('لیست ذخیره‌شده‌ها خالی است.')).toBeTruthy();
    expect(screen.getByText('روی قلب کنار هر محصول بزنید تا اینجا ذخیره شود.')).toBeTruthy();
  });

  it('shows the load error instead of the empty wishlist message', () => {
    const errorMessage = 'دریافت فهرست ذخیره‌شده‌ها انجام نشد.';
    const ids = new Set<string>();

    useWishlistMock.mockReturnValue({
      ids,
      products: [],
      loading: false,
      error: errorMessage,
      has: (productId: string) => ids.has(productId),
      toggle: vi.fn(async (_productId: string) => {}),
      reload: vi.fn(async () => {})
    });

    renderWishlist();

    expect(screen.getByText(errorMessage)).toBeTruthy();
    expect(screen.queryByText('لیست ذخیره‌شده‌ها خالی است.')).toBeNull();
  });

  it('shows the loading indicator instead of the empty wishlist message', () => {
    const ids = new Set<string>();

    useWishlistMock.mockReturnValue({
      ids,
      products: [],
      loading: true,
      error: null,
      has: (productId: string) => ids.has(productId),
      toggle: vi.fn(async (_productId: string) => {}),
      reload: vi.fn(async () => {})
    });

    const { container } = renderWishlist();

    expect(container.querySelector('[aria-busy="true"]')).toBeTruthy();
    expect(screen.queryByText('لیست ذخیره‌شده‌ها خالی است.')).toBeNull();
  });

  it('shows the unavailable-details message when saved IDs have no products', () => {
    const ids = new Set(['missing-product-id']);

    useWishlistMock.mockReturnValue({
      ids,
      products: [],
      loading: false,
      error: null,
      has: (productId: string) => ids.has(productId),
      toggle: vi.fn(async (_productId: string) => {}),
      reload: vi.fn(async () => {})
    });

    renderWishlist();

    expect(
      screen.getByText('کالایی در فهرست شما ذخیره شده است، اما جزئیات آن برای نمایش در دسترس نیست.')
    ).toBeTruthy();
    expect(screen.queryByText('لیست ذخیره‌شده‌ها خالی است.')).toBeNull();
  });

  it('includes the exact product name text in the DOM when the wishlist has a product', () => {
    const product: Product = {
      id: 'wishlist-fixture-id',
      name: 'عنوان ساختگی یکتا',
      categoryId: 'fixture-category',
      unit: 'عدد',
      price: 1000,
      currency: 'TOM',
      imageUrl: '',
      description: '',
      available: true
    };
    const ids = new Set([product.id]);

    useWishlistMock.mockReturnValue({
      ids,
      products: [product],
      loading: false,
      error: null,
      has: (productId: string) => ids.has(productId),
      toggle: vi.fn(async (_productId: string) => {}),
      reload: vi.fn(async () => {})
    });

    renderWishlist();

    expect(screen.getByText(product.name, { exact: true })).toBeTruthy();
  });
});
