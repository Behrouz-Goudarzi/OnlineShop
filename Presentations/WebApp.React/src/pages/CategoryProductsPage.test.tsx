import { cleanup, render, screen, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import type { Category } from '../api/types';
import { CategoryProductsPage } from './CategoryProductsPage';

vi.mock('../api/resources/catalog/actions/listCategories', () => ({ listCategories: vi.fn() }));
vi.mock('../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../components/ui/Breadcrumbs', () => ({ Breadcrumbs: () => null }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));
vi.mock('../components/product/ProductGrid', () => ({ ProductGrid: () => null }));

const listCategoriesMock = vi.mocked(listCategories);
const listProductsMock = vi.mocked(listProducts);

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((resolvePromise) => {
    resolve = resolvePromise;
  });
  return { promise, resolve };
}

function renderCategory(categoryId = 'cat-1') {
  return render(
    <MemoryRouter initialEntries={[`/categories/${categoryId}`]}>
      <Routes><Route path="/categories/:categoryId" element={<CategoryProductsPage />} /></Routes>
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
    const category: Category = { id: 'cat-1', name: 'غلات', icon: '' };
    listCategoriesMock.mockResolvedValue([category]);
    listProductsMock.mockResolvedValue({ items: [], totalCount: 0 });
    renderCategory();

    expect(await screen.findByRole('heading', { name: 'غلات' })).toBeTruthy();
    expect(screen.getByText('در این دسته محصولی موجود نیست.')).toBeTruthy();
    expect(screen.queryByText('این دسته‌بندی در دسترس نیست')).toBeNull();
  });

  it('distinguishes an unknown active-category id from a valid empty category', async () => {
    listCategoriesMock.mockResolvedValue([{ id: 'another-category', name: 'دیگر', icon: '' }]);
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

    await waitFor(() => expect(listProductsMock).toHaveBeenCalledTimes(1));
    expect(screen.queryByText('این دسته‌بندی در دسترس نیست')).toBeNull();
    expect(screen.queryByText('در این دسته محصولی موجود نیست.')).toBeNull();

    activeCategories.resolve([{ id: 'another-category', name: 'دیگر', icon: '' }]);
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
    listCategoriesMock.mockResolvedValue([{ id: 'cat-1', name: 'غلات', icon: '' }]);
    listProductsMock.mockRejectedValue(new Error('products unavailable'));
    renderCategory();

    expect(await screen.findByRole('alert')).toBeTruthy();
    expect(screen.queryByText('در این دسته محصولی موجود نیست.')).toBeNull();
    expect(screen.queryByText('این دسته‌بندی در دسترس نیست')).toBeNull();
  });
});
