import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { createMemoryRouter, MemoryRouter, RouterProvider, useLocation } from 'react-router-dom';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import type { Product } from '../api/types';
import { BrowsePage } from './BrowsePage';

const { cartActions } = vi.hoisted(() => ({
  cartActions: { add: vi.fn(), setQuantity: vi.fn(), remove: vi.fn() }
}));

vi.mock('../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../api/resources/catalog/actions/listCategories', () => ({ listCategories: vi.fn().mockResolvedValue([]) }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));
vi.mock('../components/ui/CategoryChips', () => ({ CategoryChips: () => null }));
vi.mock('../state/CartProvider', () => ({ useCart: () => ({ ...cartActions, busy: false, cart: { items: [] } }) }));
vi.mock('../components/ui/ImageActions', () => ({ ImageActions: () => null }));
vi.mock('../hooks/useProductStories', () => ({ useProductStories: () => [] }));
vi.mock('../components/story/StoryViewerProvider', () => ({ useStoryViewer: () => ({ open: vi.fn() }) }));

const listProductsMock = vi.mocked(listProducts);

function RouteLocation() {
  return <output data-testid="route-location">{useLocation().pathname}</output>;
}

describe('BrowsePage page query', () => {
  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it.each([
    ['fractional page', '/search?page=1.5'],
    ['infinite page', '/search?page=Infinity'],
    ['zero page', '/search?page=0'],
    ['missing page', '/search']
  ])('requests page 1 for %s', async (_description, entry) => {
    listProductsMock.mockResolvedValue({ items: [], totalCount: 0 });
    render(<MemoryRouter initialEntries={[entry]}><BrowsePage /></MemoryRouter>);

    await waitFor(() => expect(listProductsMock).toHaveBeenCalled());
    expect(listProductsMock.mock.calls[0]?.[0]?.page).toBe(1);
  });

  it('preserves a valid page and search query', async () => {
    listProductsMock.mockResolvedValue({ items: [], totalCount: 0 });
    render(<MemoryRouter initialEntries={['/search?q=%D8%A8%D8%B1%D9%86%D8%AC&page=2']}><BrowsePage /></MemoryRouter>);

    await waitFor(() => expect(listProductsMock).toHaveBeenCalled());
    expect(listProductsMock.mock.calls[0]?.[0]).toMatchObject({ search: 'برنج', page: 2 });
  });

  it('returns to the same filtered page after opening a result', async () => {
    const fixture = {
      id: 'product-1',
      name: 'Fixture rice',
      categoryId: 'cat-1',
      unit: 'bag',
      price: 1000,
      currency: 'IRR',
      imageUrl: '',
      description: '',
      available: true
    } satisfies Product;
    listProductsMock.mockResolvedValue({ items: [fixture], totalCount: 1 });
    const router = createMemoryRouter([
      { path: '/search', element: <BrowsePage /> },
      { path: '/products/:productId', element: <RouteLocation /> }
    ], {
      initialEntries: ['/search?q=%D8%A8%D8%B1%D9%86%D8%AC&category=cat-1&sort=price&page=2']
    });
    render(<RouterProvider router={router} />);

    const resultLinks = await screen.findAllByRole('link', { name: 'Fixture rice' });
    const resultLink = resultLinks.at(-1);
    if (!resultLink) throw new Error('Product result link was not rendered.');
    fireEvent.click(resultLink);
    await waitFor(() => expect(screen.getByTestId('route-location').textContent).toBe('/products/product-1'));

    await router.navigate(-1);
    await waitFor(() => expect(router.state.location.pathname).toBe('/search'));
    const returnedParams = new URLSearchParams(router.state.location.search);
    expect(returnedParams.get('q')).toBe('برنج');
    expect(returnedParams.get('category')).toBe('cat-1');
    expect(returnedParams.get('sort')).toBe('price');
    expect(returnedParams.get('page')).toBe('2');
    expect(await screen.findAllByRole('link', { name: 'Fixture rice' })).toHaveLength(2);
    await waitFor(() => expect(listProductsMock).toHaveBeenCalledTimes(2));
    expect(listProductsMock.mock.calls[1]?.[0]).toMatchObject({
      search: 'برنج',
      categoryId: 'cat-1',
      sort: 'price',
      page: 2
    });
  });
});
