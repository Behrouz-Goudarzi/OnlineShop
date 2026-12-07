import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { createMemoryRouter, MemoryRouter, RouterProvider } from 'react-router-dom';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import { BrowsePage } from './BrowsePage';
import { OffersPage } from './OffersPage';

vi.mock('../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../api/resources/catalog/actions/listCategories', () => ({ listCategories: vi.fn() }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));
vi.mock('../components/search/SearchSuggest', () => ({ SearchSuggest: () => null }));
vi.mock('../components/ui/CategoryChips', () => ({ CategoryChips: () => null }));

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
});
