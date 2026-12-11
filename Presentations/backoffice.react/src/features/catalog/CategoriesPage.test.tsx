import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { updateCategory } from '../../api/resources/catalog/actions/updateCategory';
import { uploadImage } from '../../api/resources/uploads/actions/uploadImage';
import type { CatalogCategory } from '../../api/resources/catalog/types';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { CategoriesPage } from './CategoriesPage';

vi.mock('../../api/resources/catalog/actions/listCategories', () => ({ listCategories: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/updateCategory', () => ({ updateCategory: vi.fn() }));
vi.mock('../../api/resources/uploads/actions/uploadImage', () => ({ uploadImage: vi.fn() }));

const categories: CatalogCategory[] = [
  { id: 'category-a', name: 'دسته A', slug: 'category-a', icon: 'leaf', displayOrder: 1, isActive: true },
  { id: 'category-b', name: 'دسته B', slug: 'category-b', icon: 'leaf', displayOrder: 2, isActive: true }
];

function renderCategories() {
  return render(
    <MemoryRouter>
      <ToastProvider>
        <CategoriesPage />
      </ToastProvider>
    </MemoryRouter>
  );
}

describe('CategoriesPage parent selection', () => {
  afterEach(() => vi.clearAllMocks());

  it('omits only the category currently being edited from parent options', async () => {
    const user = userEvent.setup();
    vi.mocked(listCategories).mockResolvedValue(categories);

    renderCategories();
    await screen.findByRole('heading', { name: 'دسته‌بندی‌ها' });

    await user.click(screen.getByRole('button', { name: 'ویرایش دسته A' }));
    let parentSelect = screen.getByRole('combobox', { name: 'دستهٔ والد' });
    expect(parentSelect).toHaveValue('');
    expect(within(parentSelect).getByRole('option', { name: 'بدون والد' })).toHaveValue('');
    expect(within(parentSelect).queryByRole('option', { name: 'دسته A' })).not.toBeInTheDocument();
    expect(within(parentSelect).getByRole('option', { name: 'دسته B' })).toHaveValue('category-b');

    await user.click(screen.getByRole('button', { name: 'بستن فرم' }));
    await user.click(screen.getByRole('button', { name: 'ویرایش دسته B' }));
    parentSelect = screen.getByRole('combobox', { name: 'دستهٔ والد' });
    expect(parentSelect).toHaveValue('');
    expect(within(parentSelect).getByRole('option', { name: 'بدون والد' })).toHaveValue('');
    expect(within(parentSelect).queryByRole('option', { name: 'دسته B' })).not.toBeInTheDocument();
    expect(within(parentSelect).getByRole('option', { name: 'دسته A' })).toHaveValue('category-a');
    expect(updateCategory).not.toHaveBeenCalled();
  });

  it('updates only the edited category name locally after success without reloading categories', async () => {
    const user = userEvent.setup();
    let resolveUpdate!: (value: unknown) => void;
    const updateResult = new Promise<unknown>((resolve) => { resolveUpdate = resolve; });
    vi.mocked(listCategories).mockResolvedValue(categories);
    vi.mocked(updateCategory).mockReturnValue(updateResult);

    renderCategories();
    await screen.findByRole('heading', { name: 'دسته‌بندی‌ها' });
    await waitFor(() => expect(listCategories).toHaveBeenCalledTimes(1));
    const initialListCalls = vi.mocked(listCategories).mock.calls.length;

    await user.click(screen.getByRole('button', { name: 'ویرایش دسته A' }));
    const nameInput = screen.getByLabelText('نام');
    await user.clear(nameInput);
    await user.type(nameInput, 'دسته A تازه');
    await user.click(screen.getByRole('button', { name: 'ذخیره' }));

    await waitFor(() => expect(updateCategory).toHaveBeenCalledTimes(1));
    expect(updateCategory).toHaveBeenCalledWith('category-a', expect.objectContaining({ name: 'دسته A تازه' }));
    expect(within(screen.getByRole('row', { name: /دسته A/ })).getByText('دسته A')).toBeInTheDocument();
    expect(within(screen.getByRole('row', { name: /دسته B/ })).getByText('دسته B')).toBeInTheDocument();
    expect(listCategories).toHaveBeenCalledTimes(initialListCalls);

    resolveUpdate(undefined);
    await waitFor(() => expect(screen.queryByRole('button', { name: 'بستن فرم' })).not.toBeInTheDocument());
    expect(listCategories).toHaveBeenCalledTimes(initialListCalls);
    expect(screen.getByText('دسته A تازه')).toBeInTheDocument();
    expect(screen.getByText('دسته B')).toBeInTheDocument();
  });

  it('keeps a failed rename in its editor and retries the same category without reloading', async () => {
    const user = userEvent.setup();
    const saveError = new Error('خطای ذخیرهٔ آزمایشی');
    vi.mocked(listCategories).mockResolvedValue(categories);
    vi.mocked(updateCategory)
      .mockRejectedValueOnce(saveError)
      .mockResolvedValueOnce(undefined);

    renderCategories();
    await screen.findByRole('heading', { name: 'دسته‌بندی‌ها' });
    await waitFor(() => expect(listCategories).toHaveBeenCalledTimes(1));
    const initialListCalls = vi.mocked(listCategories).mock.calls.length;

    await user.click(screen.getByRole('button', { name: 'ویرایش دسته A' }));
    const nameInput = screen.getByLabelText('نام');
    await user.clear(nameInput);
    await user.type(nameInput, 'دسته A تازه');
    await user.click(screen.getByRole('button', { name: 'ذخیره' }));

    const editor = screen.getByRole('complementary');
    expect(await within(editor).findByRole('alert')).toHaveTextContent('خطای ذخیرهٔ آزمایشی');
    expect(screen.getByLabelText('نام')).toHaveValue('دسته A تازه');
    expect(within(screen.getByRole('row', { name: /دسته A/ })).getByText('دسته A')).toBeInTheDocument();
    expect(within(screen.getByRole('row', { name: /دسته B/ })).getByText('دسته B')).toBeInTheDocument();
    expect(screen.queryByText('دسته ذخیره شد.')).not.toBeInTheDocument();
    expect(updateCategory).toHaveBeenCalledTimes(1);
    expect(updateCategory).toHaveBeenNthCalledWith(1, 'category-a', expect.objectContaining({ name: 'دسته A تازه' }));
    expect(listCategories).toHaveBeenCalledTimes(initialListCalls);

    await user.click(within(editor).getByRole('button', { name: 'ذخیره' }));
    await waitFor(() => expect(screen.queryByRole('button', { name: 'بستن فرم' })).not.toBeInTheDocument());
    expect(updateCategory).toHaveBeenCalledTimes(2);
    expect(updateCategory).toHaveBeenNthCalledWith(2, 'category-a', expect.objectContaining({ name: 'دسته A تازه' }));
    expect(screen.getByText('دسته A تازه')).toBeInTheDocument();
    expect(screen.getByText('دسته B')).toBeInTheDocument();
    expect(screen.getByText('دسته ذخیره شد.')).toBeInTheDocument();
    expect(listCategories).toHaveBeenCalledTimes(initialListCalls);
  });

  it('distinguishes a saved image removal from a failed category refresh', async () => {
    const user = userEvent.setup();
    const categoryWithImage = { ...categories[0]!, imageUrl: '/Uploads/category.png' };
    vi.mocked(listCategories)
      .mockResolvedValueOnce([categoryWithImage])
      .mockRejectedValueOnce(new Error('network unavailable'));
    vi.mocked(updateCategory).mockResolvedValue(undefined);

    renderCategories();
    await screen.findByRole('heading', { name: 'دسته‌بندی‌ها' });
    await user.click(screen.getByRole('button', { name: 'ویرایش دسته A' }));
    await user.click(screen.getByRole('button', { name: 'حذف تصویر' }));
    await user.click(screen.getByRole('button', { name: 'ذخیره' }));

    await waitFor(() => expect(updateCategory).toHaveBeenCalledWith('category-a', expect.objectContaining({ imageUrl: null })));
    expect(await screen.findByRole('alert')).toHaveTextContent('تصویر دسته ذخیره شد، اما بارگذاری دوبارهٔ دسته‌بندی‌ها ناموفق بود.');
    expect(screen.getByRole('alert')).not.toHaveTextContent('ارتباط با سرور برقرار نشد');
  });

  it('uploads an accepted image and attaches the returned URL to the category form', async () => {
    const user = userEvent.setup();
    vi.mocked(listCategories).mockResolvedValue([]);
    vi.mocked(uploadImage).mockResolvedValue({
      url: 'https://uploads.example.test/category.png', fileName: 'category.png', size: 12
    });
    const rendered = renderCategories();
    await screen.findByRole('heading', { name: 'دسته‌بندی‌ها' });
    await user.click(screen.getByRole('button', { name: 'دستهٔ تازه' }));

    const file = new File(['image bytes'], 'category.png', { type: 'image/png' });
    await user.upload(screen.getByLabelText('بارگذاری تصویر'), file);

    await waitFor(() => expect(uploadImage).toHaveBeenCalledWith(file));
    expect(screen.getByLabelText('نشانی تصویر')).toHaveValue('https://uploads.example.test/category.png');
    expect(rendered.container.querySelector('img')).toHaveAttribute('src', 'https://uploads.example.test/category.png');
  });
});
