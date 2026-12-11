import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Link, MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { getProduct } from '../../api/resources/catalog/actions/getProduct';
import { updateProductAdmin } from '../../api/resources/catalog/actions/updateProductAdmin';
import { updateProductDetails } from '../../api/resources/catalog/actions/updateProductDetails';
import { addDiscountPolicy } from '../../api/resources/catalog/actions/addDiscountPolicy';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { addProductImage } from '../../api/resources/catalog/actions/addProductImage';
import { removeProductImage } from '../../api/resources/catalog/actions/removeProductImage';
import { uploadImage } from '../../api/resources/uploads/actions/uploadImage';
import type { CatalogProduct } from '../../api/resources/catalog/types';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { ProductEditorPage } from './ProductEditorPage';

vi.mock('../../api/resources/catalog/actions/getProduct', () => ({ getProduct: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/updateProductAdmin', () => ({ updateProductAdmin: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/updateProductDetails', () => ({ updateProductDetails: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/addDiscountPolicy', () => ({ addDiscountPolicy: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/listCategories', () => ({ listCategories: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/addProductImage', () => ({ addProductImage: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/removeProductImage', () => ({ removeProductImage: vi.fn() }));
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

  it('reports a refresh failure separately after the image removal itself succeeded', async () => {
    const user = userEvent.setup();
    const productWithImage = {
      ...existingProduct,
      images: [{ id: 'image-1', url: '/Uploads/product.png', alternativeText: 'Product', displayOrder: 0, isDefault: true }]
    };
    vi.mocked(getProduct)
      .mockResolvedValueOnce(productWithImage)
      .mockRejectedValueOnce(new Error('network unavailable'));
    vi.mocked(listCategories).mockResolvedValue([]);
    vi.mocked(listProducts).mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 });
    vi.mocked(removeProductImage).mockResolvedValue(undefined);
    vi.spyOn(window, 'confirm').mockReturnValue(true);

    renderEditor();
    await screen.findByRole('heading', { name: existingProduct.name });
    await user.click(screen.getByRole('tab', { name: 'تصاویر' }));
    await user.click(screen.getByRole('button', { name: 'حذف' }));

    await waitFor(() => expect(removeProductImage).toHaveBeenCalledWith(existingProduct.id, 'image-1'));
    expect(await screen.findByRole('alert')).toHaveTextContent('عملیات حذف تصویر انجام شد، اما بازخوانی اطلاعات محصول ناموفق بود.');
    expect(screen.getByRole('alert')).not.toHaveTextContent('ارتباط با سرور برقرار نشد');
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

  it('validates the policy end beside its field, then accepts a corrected or optional end', async () => {
    const user = userEvent.setup();
    vi.mocked(getProduct).mockResolvedValue(existingProduct);
    vi.mocked(listCategories).mockResolvedValue([]);
    vi.mocked(listProducts).mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 });
    vi.mocked(addDiscountPolicy).mockResolvedValue({ productId: existingProduct.id, policyId: 'policy-1' });

    renderEditor();
    await screen.findByRole('heading', { name: 'محصول موجود' });
    await user.click(screen.getByRole('tab', { name: 'تخفیف‌ها' }));

    const nameInput = screen.getByLabelText('نام');
    const startsInput = screen.getByLabelText('شروع');
    const endsInput = screen.getByLabelText('پایان');
    await user.type(nameInput, 'سیاست زمان‌دار');
    await user.clear(startsInput);
    await user.type(startsInput, '2030-01-01T10:00');
    await user.clear(endsInput);
    await user.type(endsInput, '2030-01-01T09:00');
    await user.click(screen.getByRole('button', { name: 'افزودن سیاست' }));

    expect(addDiscountPolicy).not.toHaveBeenCalled();
    const endError = await screen.findByText('زمان پایان نمی‌تواند پیش از زمان شروع باشد.');
    expect(endsInput).toHaveAttribute('aria-invalid', 'true');
    expect(endsInput).toHaveAttribute('aria-describedby', 'policy-ends-error');
    expect(endError).toHaveAttribute('id', 'policy-ends-error');
    expect(nameInput).toHaveValue('سیاست زمان‌دار');
    expect(startsInput).toHaveValue('2030-01-01T10:00');
    expect(endsInput).toHaveValue('2030-01-01T09:00');

    await user.clear(endsInput);
    await user.type(endsInput, '2030-01-01T11:00');
    await user.click(screen.getByRole('button', { name: 'افزودن سیاست' }));
    await waitFor(() => expect(addDiscountPolicy).toHaveBeenCalledTimes(1));
    expect(addDiscountPolicy).toHaveBeenLastCalledWith(existingProduct.id, expect.objectContaining({
      name: 'سیاست زمان‌دار',
      startsAt: new Date('2030-01-01T10:00').toISOString(),
      endsAt: new Date('2030-01-01T11:00').toISOString()
    }));
    expect(screen.queryByText('زمان پایان نمی‌تواند پیش از زمان شروع باشد.')).not.toBeInTheDocument();

    await user.type(nameInput, 'سیاست بدون پایان');
    await user.clear(endsInput);
    await user.click(screen.getByRole('button', { name: 'افزودن سیاست' }));
    await waitFor(() => expect(addDiscountPolicy).toHaveBeenCalledTimes(2));
    expect(addDiscountPolicy).toHaveBeenLastCalledWith(existingProduct.id, expect.objectContaining({
      name: 'سیاست بدون پایان',
      startsAt: new Date('2030-01-01T10:00').toISOString(),
      endsAt: null
    }));
    expect(screen.queryByText('زمان پایان نمی‌تواند پیش از زمان شروع باشد.')).not.toBeInTheDocument();
  });

  it('groups validation errors by tab and focuses each invalid field from the keyboard', async () => {
    const user = userEvent.setup();
    vi.mocked(getProduct).mockResolvedValue(existingProduct);
    vi.mocked(listCategories).mockResolvedValue([]);
    vi.mocked(listProducts).mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 });

    renderEditor();
    await screen.findByRole('heading', { name: 'محصول موجود' });
    const nameInput = screen.getByLabelText('نام محصول');
    await user.clear(nameInput);
    await user.click(screen.getByRole('tab', { name: 'قیمت و تعداد' }));
    const priceInput = screen.getByLabelText('قیمت واحد');
    await user.clear(priceInput);
    await user.type(priceInput, '0');
    await user.click(screen.getByRole('button', { name: 'ذخیرهٔ محصول' }));

    const summary = screen.getByRole('region', { name: 'خطاهای اعتبارسنجی' });
    expect(within(summary).getByRole('heading', { name: 'مشخصات' })).toBeInTheDocument();
    expect(within(summary).getByRole('heading', { name: 'قیمت و تعداد' })).toBeInTheDocument();
    expect(within(summary).getByRole('button', { name: /نام محصول/ })).toBeInTheDocument();
    expect(within(summary).getByRole('button', { name: /قیمت واحد/ })).toBeInTheDocument();
    expect(updateProductAdmin).not.toHaveBeenCalled();

    await user.tab();
    expect(within(summary).getByRole('button', { name: /نام محصول/ })).toHaveFocus();
    await user.keyboard('{Enter}');
    expect(screen.getByRole('tab', { name: 'مشخصات' })).toHaveAttribute('aria-selected', 'true');
    expect(screen.getByLabelText('نام محصول')).toHaveFocus();

    const priceIssue = within(summary).getByRole('button', { name: /قیمت واحد/ });
    for (let attempt = 0; attempt < 12 && document.activeElement !== priceIssue; attempt += 1) {
      await user.tab({ shift: true });
    }
    expect(priceIssue).toHaveFocus();
    await user.keyboard('{Enter}');
    expect(screen.getByRole('tab', { name: 'قیمت و تعداد' })).toHaveAttribute('aria-selected', 'true');
    expect(screen.getByLabelText('قیمت واحد')).toHaveFocus();

    await user.click(screen.getByRole('tab', { name: 'مشخصات' }));
    await user.type(screen.getByLabelText('نام محصول'), 'نام اصلاح‌شده');
    await user.click(screen.getByRole('button', { name: 'ذخیرهٔ محصول' }));
    expect(within(summary).queryByRole('button', { name: /نام محصول/ })).not.toBeInTheDocument();
    expect(within(summary).getByRole('button', { name: /قیمت واحد/ })).toBeInTheDocument();
    expect(updateProductAdmin).not.toHaveBeenCalled();
  });
});
