import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Link, MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { getProduct } from '../../api/resources/catalog/actions/getProduct';
import { updateProductAdmin } from '../../api/resources/catalog/actions/updateProductAdmin';
import { updateProductDetails } from '../../api/resources/catalog/actions/updateProductDetails';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { addProductImage } from '../../api/resources/catalog/actions/addProductImage';
import { uploadImage } from '../../api/resources/uploads/actions/uploadImage';
import type { CatalogProduct } from '../../api/resources/catalog/types';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { ProductEditorPage } from './ProductEditorPage';

vi.mock('../../api/resources/catalog/actions/getProduct', () => ({ getProduct: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/updateProductAdmin', () => ({ updateProductAdmin: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/updateProductDetails', () => ({ updateProductDetails: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/listCategories', () => ({ listCategories: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/addProductImage', () => ({ addProductImage: vi.fn() }));
vi.mock('../../api/resources/uploads/actions/uploadImage', () => ({ uploadImage: vi.fn() }));

const existingProduct: CatalogProduct = {
  id: 'existing-product', name: 'محصول موجود', categoryId: 'category-1', unit: 'Piece', price: 1000,
  currency: 'IRR', imageUrl: '', description: 'توضیح محصول موجود', available: true, salesUnit: 'Piece',
  salesUnitTitle: 'عدد', pricePerUnit: 1000, minimumOrderQuantity: 1, orderIncrement: 1,
  status: 'Draft', statusTitle: 'پیش‌نویس', stockQuantity: 5, quantityDiscounts: [], images: [],
  bundleItems: [], tags: [], relatedProducts: [], priceHistory: [], discountPolicies: []
};

function CurrentPath() {
  return <output data-testid="current-path">{useLocation().pathname}</output>;
}

function renderEditor() {
  return render(
    <MemoryRouter initialEntries={['/catalog/existing-product']}>
      <ToastProvider>
        <Routes>
          <Route path="/catalog/:productId" element={<ProductEditorPage />} />
          <Route path="/catalog" element={<Link to="/catalog/existing-product">Catalog list</Link>} />
        </Routes>
        <CurrentPath />
      </ToastProvider>
    </MemoryRouter>
  );
}

describe('ProductEditorPage image attachment', () => {
  afterEach(() => vi.clearAllMocks());

  it('does not report gallery success when upload succeeds but gallery attachment fails', async () => {
    const user = userEvent.setup();
    let rejectAttachment!: (reason: Error) => void;
    const attachment = new Promise<never>((_resolve, reject) => { rejectAttachment = reject; });
    vi.mocked(getProduct).mockResolvedValue(existingProduct);
    vi.mocked(listCategories).mockResolvedValue([]);
    vi.mocked(listProducts).mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 });
    vi.mocked(uploadImage).mockResolvedValue({ url: 'https://uploads.example.test/os097-image.png', fileName: 'os097-image.png', size: 12 });
    vi.mocked(addProductImage).mockReturnValue(attachment);

    render(
      <MemoryRouter initialEntries={['/catalog/existing-product']}>
        <ToastProvider>
          <Routes>
            <Route path="/catalog/:productId" element={<ProductEditorPage />} />
          </Routes>
        </ToastProvider>
      </MemoryRouter>
    );

    await screen.findByRole('heading', { name: 'محصول موجود' });
    await user.click(screen.getByRole('tab', { name: 'تصاویر' }));
    const file = new File(['local image bytes'], 'os097-image.png', { type: 'image/png' });
    await user.upload(screen.getByLabelText('انتخاب و بارگذاری'), file);

    await waitFor(() => expect(uploadImage).toHaveBeenCalledWith(file));
    await waitFor(() => expect(addProductImage).toHaveBeenCalledWith(
      'existing-product', 'https://uploads.example.test/os097-image.png', 'محصول موجود', false
    ));
    expect(screen.queryByText('تصویر به گالری اضافه شد.')).not.toBeInTheDocument();

    rejectAttachment(new Error('اتصال تصویر به گالری انجام نشد.'));

    expect(await screen.findByRole('alert')).toHaveTextContent('اتصال تصویر به گالری انجام نشد.');
    expect(screen.queryByText('تصویر به گالری اضافه شد.')).not.toBeInTheDocument();
    expect(within(screen.getByRole('region', { name: 'تصاویر محصول' })).getByText('هنوز تصویری برای این محصول ثبت نشده است.')).toBeInTheDocument();
    expect(uploadImage).toHaveBeenCalledTimes(1);
    expect(addProductImage).toHaveBeenCalledTimes(1);
  });

  it('lets the operator continue editing or explicitly leave a changed product without saving', async () => {
    const user = userEvent.setup();
    vi.mocked(getProduct).mockResolvedValue(existingProduct);
    vi.mocked(listCategories).mockResolvedValue([]);
    vi.mocked(listProducts).mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 });

    renderEditor();
    await screen.findByRole('heading', { name: 'محصول موجود' });
    const nameInput = screen.getByLabelText('نام محصول');
    const descriptionInput = screen.getByLabelText('توضیح');
    await user.clear(nameInput);
    await user.type(nameInput, 'نام ویرایش‌نشده');
    await user.clear(descriptionInput);
    await user.type(descriptionInput, 'توضیح ویرایش‌نشده');

    await user.click(screen.getByRole('link', { name: 'بازگشت به محصولات' }));

    expect(screen.getByTestId('current-path')).toHaveTextContent('/catalog/existing-product');
    const confirmation = screen.getByRole('alertdialog');
    await user.click(within(confirmation).getByRole('button', { name: 'ادامهٔ ویرایش' }));
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();
    expect(screen.getByTestId('current-path')).toHaveTextContent('/catalog/existing-product');
    expect(screen.getByLabelText('نام محصول')).toHaveValue('نام ویرایش‌نشده');
    expect(screen.getByLabelText('توضیح')).toHaveValue('توضیح ویرایش‌نشده');
    expect(updateProductAdmin).not.toHaveBeenCalled();
    expect(updateProductDetails).not.toHaveBeenCalled();

    await user.click(screen.getByRole('link', { name: 'بازگشت به محصولات' }));
    const secondConfirmation = screen.getByRole('alertdialog');
    await user.click(within(secondConfirmation).getByRole('button', { name: 'خروج بدون ذخیره' }));

    expect(await screen.findByTestId('current-path')).toHaveTextContent('/catalog');
    expect(updateProductAdmin).not.toHaveBeenCalled();
    expect(updateProductDetails).not.toHaveBeenCalled();
  });

  it('returns directly when the form is unchanged or manually restored to its original values', async () => {
    const user = userEvent.setup();
    vi.mocked(getProduct).mockResolvedValue(existingProduct);
    vi.mocked(listCategories).mockResolvedValue([]);
    vi.mocked(listProducts).mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 });

    renderEditor();
    await screen.findByRole('heading', { name: 'محصول موجود' });
    await user.click(screen.getByRole('link', { name: 'بازگشت به محصولات' }));
    expect(await screen.findByTestId('current-path')).toHaveTextContent('/catalog');
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();

    await user.click(screen.getByRole('link', { name: 'Catalog list' }));
    await screen.findByRole('heading', { name: 'محصول موجود' });
    const nameInput = screen.getByLabelText('نام محصول');
    await user.clear(nameInput);
    await user.type(nameInput, 'نام موقت');
    await user.clear(nameInput);
    await user.type(nameInput, existingProduct.name);

    await user.click(screen.getByRole('link', { name: 'بازگشت به محصولات' }));
    expect(await screen.findByTestId('current-path')).toHaveTextContent('/catalog');
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument();
    expect(updateProductAdmin).not.toHaveBeenCalled();
    expect(updateProductDetails).not.toHaveBeenCalled();
  });
});
