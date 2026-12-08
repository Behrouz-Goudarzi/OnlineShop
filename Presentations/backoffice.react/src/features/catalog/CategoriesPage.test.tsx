import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { updateCategory } from '../../api/resources/catalog/actions/updateCategory';
import type { CatalogCategory } from '../../api/resources/catalog/types';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { CategoriesPage } from './CategoriesPage';

vi.mock('../../api/resources/catalog/actions/listCategories', () => ({ listCategories: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/updateCategory', () => ({ updateCategory: vi.fn() }));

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
});
