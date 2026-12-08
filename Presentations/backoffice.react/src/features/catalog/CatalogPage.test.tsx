import { afterEach, describe, expect, it, vi } from 'vitest';
import { act, render, screen, waitFor } from '@testing-library/react';
import { Profiler } from 'react';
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

  it('measures data calls and React commits for one controlled next-page click twice', async () => {
    const observations: Array<{
      run: number;
      productCalls: number;
      categoryCalls: number;
      profilerCommits: number;
      requestedPage: number;
      requestedSearch: string | undefined;
    }> = [];

    for (const run of [1, 2]) {
      let resolveSecondPage!: (result: Awaited<ReturnType<typeof listProducts>>) => void;
      const secondPage = new Promise<Awaited<ReturnType<typeof listProducts>>>((resolve) => {
        resolveSecondPage = resolve;
      });
      const firstProduct = product(`os096-page-one-${run}`, `ردیف متمایز صفحه اول ${run}`);
      const secondProduct = product(`os096-page-two-${run}`, `ردیف متمایز صفحه دوم ${run}`);
      vi.mocked(listProducts).mockReset().mockImplementation(({ page }) => page === 1
        ? Promise.resolve({ items: [firstProduct], totalCount: 21, page: 1, pageSize: 20 })
        : secondPage);
      vi.mocked(listCategories).mockReset().mockResolvedValue([]);

      const commits: string[] = [];
      const rendered = render(
        <MemoryRouter>
          <ToastProvider>
            <Profiler id="catalog" onRender={(_id, phase) => commits.push(phase)}>
              <CatalogPage />
            </Profiler>
          </ToastProvider>
        </MemoryRouter>
      );

      await screen.findByText(firstProduct.name);
      await waitFor(() => expect(listCategories).toHaveBeenCalledTimes(1));
      await act(async () => {});

      const initialProductCalls = vi.mocked(listProducts).mock.calls.length;
      const initialCategoryCalls = vi.mocked(listCategories).mock.calls.length;
      commits.length = 0;

      await userEvent.setup().click(screen.getByRole('button', { name: 'بعدی' }));
      await waitFor(() => expect(listProducts).toHaveBeenCalledTimes(initialProductCalls + 1));
      const [requestedInput] = vi.mocked(listProducts).mock.calls.at(-1)!;
      expect(requestedInput).toMatchObject({ page: 2, pageSize: 20 });

      await act(async () => {
        resolveSecondPage({ items: [secondProduct], totalCount: 21, page: 2, pageSize: 20 });
        await secondPage;
      });
      expect(await screen.findByText(secondProduct.name)).toBeInTheDocument();
      expect(screen.getByRole('navigation', { name: 'صفحه‌بندی محصولات' })).toHaveTextContent(/صفحهٔ\s*۲\s*از\s*۲/);

      const observation = {
        run,
        productCalls: vi.mocked(listProducts).mock.calls.length - initialProductCalls,
        categoryCalls: vi.mocked(listCategories).mock.calls.length - initialCategoryCalls,
        profilerCommits: commits.length,
        requestedPage: requestedInput.page,
        requestedSearch: requestedInput.search
      };
      expect(observation.productCalls).toBe(1);
      expect(observation.categoryCalls).toBe(0);
      expect(observation.profilerCommits).toBeGreaterThan(0);
      observations.push(observation);
      rendered.unmount();
    }

    console.info(`OS-096 observed measurements: ${JSON.stringify(observations)}; StrictMode: disabled`);
  });
});
