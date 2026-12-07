import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { createMemoryRouter, MemoryRouter, RouterProvider } from 'react-router-dom';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import type { Product, ProductPage } from '../api/types';
import { BrowsePage } from './BrowsePage';
import { OffersPage } from './OffersPage';

vi.mock('../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../api/resources/catalog/actions/listCategories', () => ({ listCategories: vi.fn() }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));
vi.mock('../components/search/SearchSuggest', () => ({ SearchSuggest: () => null }));
vi.mock('../components/ui/CategoryChips', () => ({ CategoryChips: () => null }));
vi.mock('../components/product/ProductGrid', () => ({
  ProductGrid: ({ products }: { products: Product[] }) => (
    <div data-testid="product-grid">
      {products.map((product) => <article data-testid="product-card" key={product.id}>{product.name}</article>)}
    </div>
  )
}));

const listProductsMock = vi.mocked(listProducts);
const listCategoriesMock = vi.mocked(listCategories);

function renderOffers() {
  return render(
    <MemoryRouter>
      <OffersPage />
    </MemoryRouter>
  );
}

describe('Storefront OffersPage', () => {
  beforeEach(() => {
    const emptyProductPage = {
      items: [],
      totalCount: 0
    } satisfies Awaited<ReturnType<typeof listProducts>>;

    listProductsMock.mockResolvedValue(emptyProductPage);
    listCategoriesMock.mockResolvedValue([]);
  });

  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('shows the empty offers message after a successful empty product response', async () => {
    renderOffers();

    expect(await screen.findByText('در میان کالاهای بررسی‌شده، پیشنهاد ویژه‌ای پیدا نشد')).toBeTruthy();
    expect(screen.getByText('به‌زودی تخفیف‌های تازه اضافه می‌شود.')).toBeTruthy();
  });

  it('follows the empty-state browse-products link to the registered search route', async () => {
    const router = createMemoryRouter([
      { path: '/offers', element: <OffersPage /> },
      { path: '/search', element: <BrowsePage /> }
    ], { initialEntries: ['/offers'] });
    render(<RouterProvider router={router} />);

    expect(await screen.findByText('در میان کالاهای بررسی‌شده، پیشنهاد ویژه‌ای پیدا نشد')).toBeTruthy();
    expect(screen.queryByRole('alert')).toBeNull();
    const browseLink = await screen.findByRole('link', { name: 'مرور محصولات' });
    fireEvent.click(browseLink);

    await waitFor(() => expect(router.state.location.pathname).toBe('/search'));
    await waitFor(() => expect(listProductsMock).toHaveBeenCalledTimes(2));
    expect(listProductsMock.mock.calls[1]?.[0]).toMatchObject({ page: 1, pageSize: 12 });
    expect(await screen.findByRole('heading', { name: 'همه محصولات' })).toBeTruthy();
  });

  it('measures received products against rendered offer cards for this fixture', async () => {
    const product = (id: string, originalPrice?: number | null): Product => ({
      id,
      name: `Fixture ${id}`,
      categoryId: 'category-1',
      unit: 'piece',
      price: 100,
      currency: 'IRR',
      imageUrl: '',
      description: '',
      available: true,
      originalPrice
    });
    const response: ProductPage = {
      items: [product('discount-a', 150), product('regular-a', null), product('discount-b', 200), product('regular-b', 100), product('regular-c')],
      totalCount: 99
    };
    const responsesReturned: ProductPage[] = [];
    listProductsMock.mockImplementation(async () => {
      responsesReturned.push(response);
      return response;
    });

    renderOffers();

    const cards = await screen.findAllByTestId('product-card');
    const receivedCount = responsesReturned.reduce((total, page) => total + page.items.length, 0);
    const renderedCount = within(screen.getByTestId('product-grid')).getAllByTestId('product-card').length;
    const ratio = receivedCount / renderedCount;

    expect(receivedCount).toBe(5);
    expect(renderedCount).toBe(cards.length);
    expect(renderedCount).toBe(2);
    expect(ratio).toBe(2.5);
  });
});
