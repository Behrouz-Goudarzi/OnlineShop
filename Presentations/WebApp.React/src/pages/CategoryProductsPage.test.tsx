import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createMemoryRouter, MemoryRouter, Route, Routes, RouterProvider, useLocation } from 'react-router-dom';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import type { Category } from '../api/types';
import type { Product } from '../api/types';
import { CategoryProductsPage } from './CategoryProductsPage';
import { CategoriesPage } from './CategoriesPage';

vi.mock('../api/resources/catalog/actions/listCategories', () => ({ listCategories: vi.fn() }));
vi.mock('../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));
vi.mock('../components/product/ProductGrid', () => ({
  ProductGrid: ({ products }: { products: Array<{ id: string; name: string }> }) => (
    <div>{products.map((product) => <span key={product.id}>{product.name}</span>)}</div>
  )
}));

const listCategoriesMock = vi.mocked(listCategories);
const listProductsMock = vi.mocked(listProducts);

function CurrentPath() {
  const location = useLocation();
  return <output data-testid="current-path">{location.pathname}{location.search}</output>;
}

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((resolvePromise) => {
    resolve = resolvePromise;
  });
  return { promise, resolve };
}

function renderCategory(categorySlug = 'whole-grains') {
  return render(
    <MemoryRouter initialEntries={[`/categories/${categorySlug}`]}>
      <Routes><Route path="/categories/:categorySlug" element={<CategoryProductsPage />} /></Routes>
    </MemoryRouter>
  );
}

describe('CategoryProductsPage category availability', () => {
  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  beforeEach(() => {
    listCategoriesMock.mockResolvedValue([]);
  });

  it('shows the name and empty-products message for a known active category', async () => {
    const category: Category = { id: 'cat-1', slug: 'whole-grains', name: 'غلات', icon: '' };
    listCategoriesMock.mockResolvedValue([category]);
    listProductsMock.mockResolvedValue({ items: [], totalCount: 0 });
    renderCategory();

    expect(await screen.findByRole('heading', { name: 'غلات' })).toBeTruthy();
    expect(listProductsMock).toHaveBeenCalledWith(expect.objectContaining({ categoryId: 'cat-1' }), expect.any(AbortSignal));
    expect(await screen.findByText('در این دسته محصولی موجود نیست.')).toBeTruthy();
    expect(screen.queryByText('این دسته‌بندی در دسترس نیست')).toBeNull();
  });

  it('redirects an existing category-id URL to its slug and keeps the query', async () => {
    listCategoriesMock.mockResolvedValue([{ id: 'cat-1', slug: 'whole-grains', name: 'غلات', icon: '' }]);
    listProductsMock.mockResolvedValue({ items: [], totalCount: 0 });
    const router = createMemoryRouter([
      { path: '/categories/:categorySlug', element: <><CurrentPath /><CategoryProductsPage /></> }
    ], { initialEntries: ['/categories/cat-1?sort=price-desc'] });
    render(<RouterProvider router={router} />);

    await waitFor(() => expect(screen.getByTestId('current-path').textContent).toBe('/categories/whole-grains?sort=price-desc'));
    expect(router.state.location.pathname).toBe('/categories/whole-grains');
  });

  it('distinguishes an unknown active-category id from a valid empty category', async () => {
    listCategoriesMock.mockResolvedValue([{ id: 'another-category', slug: 'other', name: 'دیگر', icon: '' }]);
    listProductsMock.mockResolvedValue({ items: [], totalCount: 0 });
    renderCategory();

    expect(await screen.findByText('این دسته‌بندی در دسترس نیست')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'رفتن به دسته‌بندی‌ها' }).getAttribute('href')).toBe('/categories');
    expect(screen.queryByText('در این دسته محصولی موجود نیست.')).toBeNull();
  });

  it('does not decide category availability until the active-category list resolves', async () => {
    const activeCategories = deferred<Category[]>();
    listCategoriesMock.mockReturnValue(activeCategories.promise);
    listProductsMock.mockResolvedValue({ items: [], totalCount: 0 });
    renderCategory();

    expect(listProductsMock).not.toHaveBeenCalled();
    expect(screen.queryByText('این دسته‌بندی در دسترس نیست')).toBeNull();
    expect(screen.queryByText('در این دسته محصولی موجود نیست.')).toBeNull();

    activeCategories.resolve([{ id: 'another-category', slug: 'other', name: 'دیگر', icon: '' }]);
    expect(await screen.findByText('این دسته‌بندی در دسترس نیست')).toBeTruthy();
  });

  it('shows a category-list loading error instead of declaring the id unavailable', async () => {
    listCategoriesMock.mockRejectedValue(new Error('categories unavailable'));
    listProductsMock.mockResolvedValue({ items: [], totalCount: 0 });
    renderCategory();

    expect(await screen.findByText('بارگیری فهرست دسته‌بندی‌ها ناموفق بود.')).toBeTruthy();
    expect(screen.queryByText('این دسته‌بندی در دسترس نیست')).toBeNull();
    expect(screen.queryByText('در این دسته محصولی موجود نیست.')).toBeNull();
  });

  it('preserves product-load errors for a known category instead of showing an empty state', async () => {
    listCategoriesMock.mockResolvedValue([{ id: 'cat-1', slug: 'whole-grains', name: 'غلات', icon: '' }]);
    listProductsMock.mockRejectedValue(new Error('products unavailable'));
    renderCategory();

    expect(await screen.findByRole('alert')).toBeTruthy();
    expect(screen.queryByText('در این دسته محصولی موجود نیست.')).toBeNull();
    expect(screen.queryByText('این دسته‌بندی در دسترس نیست')).toBeNull();
  });

  it('requests page one on the first real navigation from category A page two to category B', async () => {
    const categories: Category[] = [
      { id: 'cat-a', slug: 'alpha', name: 'آلفا', icon: '' },
      { id: 'cat-b', slug: 'beta', name: 'بتا', icon: '' }
    ];
    const productA = {
      id: 'product-a', name: 'Product A page two', categoryId: 'cat-a', unit: 'bag', price: 1000,
      currency: 'IRR', imageUrl: '', description: '', available: true
    } satisfies Product;
    const productB = {
      id: 'product-b', name: 'Product B first page', categoryId: 'cat-b', unit: 'bag', price: 1000,
      currency: 'IRR', imageUrl: '', description: '', available: true
    } satisfies Product;
    listCategoriesMock.mockResolvedValue(categories);
    listProductsMock.mockResolvedValueOnce({ items: [productA], totalCount: 25 })
      .mockResolvedValueOnce({ items: [productB], totalCount: 1 });
    const router = createMemoryRouter([
      { path: '/categories', element: <CategoriesPage /> },
      { path: '/categories/:categorySlug', element: <CategoryProductsPage /> }
    ], { initialEntries: ['/categories/alpha?page=2'] });
    render(<RouterProvider router={router} />);

    expect(await screen.findByText('Product A page two')).toBeTruthy();
    expect(router.state.location.search).toBe('?page=2');
    expect(listProductsMock.mock.calls[0]?.[0]).toMatchObject({ categoryId: 'cat-a', page: 2 });

    fireEvent.click(screen.getByRole('link', { name: 'دسته‌بندی‌ها' }));
    await waitFor(() => expect(router.state.location.pathname).toBe('/categories'));
    const categoryBLink = document.querySelector<HTMLAnchorElement>('a[href="/categories/beta"]');
    if (!categoryBLink) throw new Error('The actual category B link was not rendered.');
    fireEvent.click(categoryBLink);

    await waitFor(() => expect(router.state.location.pathname).toBe('/categories/beta'));
    expect(router.state.location.search).toBe('');
    await waitFor(() => expect(listProductsMock).toHaveBeenCalledTimes(2));
    expect(listProductsMock.mock.calls[1]?.[0]).toMatchObject({ categoryId: 'cat-b', page: 1 });
    expect(listProductsMock.mock.calls.filter(([query]) => query?.categoryId === 'cat-b')
      .every(([query]) => query?.page !== 2)).toBe(true);
    expect(await screen.findByText('Product B first page')).toBeTruthy();
  });

  it('uses links for breadcrumb ancestors and plain current-page text for the active category', async () => {
    listCategoriesMock.mockResolvedValue([{ id: 'cat-b', slug: 'beta', name: 'بتا', icon: '' }]);
    listProductsMock.mockResolvedValue({ items: [], totalCount: 0 });
    renderCategory('beta');

    expect(await screen.findByRole('heading', { name: 'بتا' })).toBeTruthy();
    const breadcrumb = screen.getByRole('navigation', { name: 'مسیر صفحه' });
    expect(breadcrumb.querySelector('a[href="/"]')?.textContent).toBe('خانه');
    expect(breadcrumb.querySelector('a[href="/categories"]')?.textContent).toBe('دسته‌بندی‌ها');
    const currentPage = breadcrumb.querySelector('[aria-current="page"]');
    expect(currentPage?.textContent).toBe('بتا');
    expect(breadcrumb.querySelectorAll('[aria-current="page"]')).toHaveLength(1);
    expect(currentPage?.tagName).toBe('SPAN');
    expect(currentPage?.closest('a')).toBeNull();
    expect(breadcrumb.querySelector('a[href="/categories/beta"]')).toBeNull();
  });
});
