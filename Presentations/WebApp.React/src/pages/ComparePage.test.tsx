import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { formatMoney } from '../components/ui/Price';

const { getProduct, remove, clear } = vi.hoisted(() => ({
  getProduct: vi.fn(),
  remove: vi.fn(),
  clear: vi.fn()
}));

vi.mock('../api/resources/catalog/actions/getProduct', () => ({ getProduct }));
vi.mock('../state/CompareProvider', () => ({
  useCompare: () => ({ ids: ['product-first', 'product-offline', 'product-third'], remove, clear })
}));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));

import { ComparePage } from './ComparePage';

function product(id: string, name: string, price: number) {
  return { id, name, categoryId: 'category-1', unit: 'بسته', price, currency: 'IRR', imageUrl: '', description: '', available: true };
}

describe('ComparePage', () => {
  beforeEach(() => {
    getProduct.mockReset().mockImplementation((id: string) => {
      if (id === 'product-offline') return Promise.reject(new Error('offline'));
      return Promise.resolve(id === 'product-first'
        ? product(id, 'First product', 1000)
        : product(id, 'Third product', 3000));
    });
    remove.mockReset();
    clear.mockReset();
  });
  afterEach(cleanup);

  it('keeps healthy products in selection order and reports the failed product in its own column', async () => {
    render(<MemoryRouter><ComparePage /></MemoryRouter>);

    const table = await screen.findByRole('table');
    const headerRow = table.querySelector('thead tr');
    if (!(headerRow instanceof HTMLElement)) throw new Error('Compare table header row is missing.');
    const headers = within(headerRow).getAllByRole('columnheader');
    expect(headers).toHaveLength(4);
    expect(headers.at(0)!.textContent).toBe('ویژگی');
    expect(headers.at(1)!.textContent).toBe('First product');
    expect(headers.at(2)!.textContent).toContain('product-offline');
    expect(headers.at(2)!.textContent).toContain('بارگیری');
    expect(headers.at(3)!.textContent).toBe('Third product');
    expect(within(table).getByText('First product')).toBeTruthy();
    expect(within(table).getByText('Third product')).toBeTruthy();
    expect(within(table).getByRole('alert').textContent).toContain('product-offline');

    const priceRow = within(table).getByRole('row', { name: /قیمت/ });
    const priceCells = within(priceRow).getAllByRole('cell');
    expect(priceCells).toHaveLength(3);
    expect(priceCells.at(0)!.textContent).toBe(formatMoney(1000, 'IRR'));
    expect(priceCells.at(1)!.textContent).toBe('—');
    expect(priceCells.at(2)!.textContent).toBe(formatMoney(3000, 'IRR'));
    expect(getProduct.mock.calls.map(([id]) => id)).toEqual(['product-first', 'product-offline', 'product-third']);
  });

  it('removes the failed product when its own column remove button is clicked', async () => {
    render(<MemoryRouter><ComparePage /></MemoryRouter>);

    const table = await screen.findByRole('table');
    await screen.findByRole('alert');
    const headerRow = table.querySelector('thead tr');
    if (!(headerRow instanceof HTMLElement)) throw new Error('Compare table header row is missing.');
    const headers = within(headerRow).getAllByRole('columnheader');
    const failedColumnIndex = headers.findIndex((header) => header.textContent?.includes('product-offline'));
    expect(failedColumnIndex).toBe(2);

    const deleteRow = within(table).getByRole('row', { name: /حذف/ });
    const deleteCells = within(deleteRow).getAllByRole('cell');
    const failedCell = deleteCells.at(failedColumnIndex - 1);
    if (!failedCell) throw new Error('Remove cell for failed comparison column is missing.');
    fireEvent.click(within(failedCell).getByRole('button', { name: 'حذف' }));

    expect(remove).toHaveBeenCalledTimes(1);
    expect(remove).toHaveBeenCalledWith('product-offline');
  });
});
