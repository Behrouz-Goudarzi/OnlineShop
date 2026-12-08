import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Link, MemoryRouter, Route, Routes } from 'react-router-dom';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { publishProduct } from '../../api/resources/catalog/actions/publishProduct';
import { archiveProduct } from '../../api/resources/catalog/actions/archiveProduct';
import { ToastProvider } from '../../components/ui/ToastProvider';
import type { CatalogProductListItem } from '../../api/resources/catalog/types';
import { CatalogPage } from './CatalogPage';

vi.mock('../../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/listCategories', () => ({ listCategories: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/publishProduct', () => ({ publishProduct: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/archiveProduct', () => ({ archiveProduct: vi.fn() }));

const product = (id: string, name: string): CatalogProductListItem => ({
  id, name, categoryId: 'category-1', unit: 'Piece', price: 1000, currency: 'IRR', imageUrl: '',
  description: '', available: true, salesUnit: 'Piece', salesUnitTitle: 'عدد', pricePerUnit: 1000,
  minimumOrderQuantity: 1, orderIncrement: 1, status: 'Draft', statusTitle: 'پیش‌نویس', stockQuantity: 5
});

function EditorRoute() {
  return <Link to="/catalog">بازگشت به محصولات</Link>;
}

function renderCatalog() {
  return render(
    <MemoryRouter initialEntries={['/catalog']}>
      <ToastProvider>
        <Routes>
          <Route path="/catalog" element={<CatalogPage />} />
          <Route path="/catalog/:productId" element={<EditorRoute />} />
        </Routes>
      </ToastProvider>
    </MemoryRouter>
  );
}

describe('CatalogPage', () => {
  afterEach(() => vi.clearAllMocks());

  it('restores the submitted search and page after returning from product editing', async () => {
    const user = userEvent.setup();
    vi.mocked(listCategories).mockResolvedValue([]);
    vi.mocked(listProducts).mockImplementation(async ({ page, search }) => ({
      items: search === 'محصول ویژه' && page === 2
        ? [product('page-two-product', 'محصول صفحه دوم ویژه')]
        : search === 'محصول ویژه'
          ? [product('page-one-product', 'محصول صفحه اول ویژه')]
          : [product('default-product', 'محصول پیش‌فرض')],
      totalCount: search === 'محصول ویژه' ? 21 : 1,
      page,
      pageSize: 20
    }));

    renderCatalog();
    await screen.findByText('محصول پیش‌فرض');

    await user.type(screen.getByPlaceholderText('نام یا توضیح محصول'), 'محصول ویژه');
    await user.click(screen.getByRole('button', { name: 'جست‌وجو' }));
    await screen.findByText('محصول صفحه اول ویژه');
    await user.click(screen.getByRole('button', { name: 'بعدی' }));
    await screen.findByText('محصول صفحه دوم ویژه');
    expect(screen.getByRole('navigation', { name: 'صفحه‌بندی محصولات' })).toHaveTextContent(/صفحهٔ\s*۲\s*از\s*۲/);

    await user.click(screen.getByRole('link', { name: 'ویرایش محصول صفحه دوم ویژه' }));
    await user.click(screen.getByRole('link', { name: 'بازگشت به محصولات' }));

    expect(await screen.findByPlaceholderText('نام یا توضیح محصول')).toHaveValue('محصول ویژه');
    expect(await screen.findByRole('navigation', { name: 'صفحه‌بندی محصولات' })).toHaveTextContent(/صفحهٔ\s*۲\s*از\s*۲/);
    expect(await screen.findByText('محصول صفحه دوم ویژه')).toBeInTheDocument();
    await waitFor(() => expect(listProducts).toHaveBeenLastCalledWith(
      { page: 2, pageSize: 20, search: 'محصول ویژه', status: undefined }, expect.any(AbortSignal)
    ));
    await user.clear(screen.getByPlaceholderText('نام یا توضیح محصول'));
    await user.type(screen.getByPlaceholderText('نام یا توضیح محصول'), 'جست‌وجوی تازه');
    await user.click(screen.getByRole('button', { name: 'جست‌وجو' }));
    await waitFor(() => expect(listProducts).toHaveBeenLastCalledWith(
      { page: 1, pageSize: 20, search: 'جست‌وجوی تازه', status: undefined }, expect.any(AbortSignal)
    ));
    expect(publishProduct).not.toHaveBeenCalled();
    expect(archiveProduct).not.toHaveBeenCalled();
  });
});
