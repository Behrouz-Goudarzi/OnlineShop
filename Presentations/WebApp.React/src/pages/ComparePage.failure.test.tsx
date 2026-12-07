import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';

const { getProduct } = vi.hoisted(() => ({ getProduct: vi.fn() }));

vi.mock('../api/resources/catalog/actions/getProduct', () => ({ getProduct }));
vi.mock('../state/WishlistProvider', () => ({ useWishlist: () => ({ has: () => false, toggle: vi.fn() }) }));
vi.mock('../components/ui/ToastProvider', () => ({ useToast: () => ({ push: vi.fn() }) }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));

import { ImageActions } from '../components/ui/ImageActions';
import { CompareProvider } from '../state/CompareProvider';
import { ComparePage } from './ComparePage';
import type { Product } from '../api/types';

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((res, rej) => {
    resolve = res;
    reject = rej;
  });
  return { promise, resolve, reject };
}

function product(id: string, name: string, unit: string): Product {
  return { id, name, categoryId: 'category-1', unit, price: 1250, currency: 'IRR', imageUrl: '', description: '', available: true };
}

describe('ComparePage product detail failures', () => {
  afterEach(() => {
    cleanup();
    window.localStorage.clear();
    getProduct.mockReset();
  });

  it('keeps product A details in A column when selected product B fails to load', async () => {
    const failedB = deferred<Product>();
    const productA = product('product-a', 'Product A unique name', 'unit-A-detail');
    getProduct.mockImplementation((id: string) => id === 'product-a' ? Promise.resolve(productA) : failedB.promise);

    render(
      <MemoryRouter>
        <CompareProvider>
          <ImageActions productId="product-a" productName="Product A unique name" />
          <ImageActions productId="product-b" productName="Product B unique name" />
          <ComparePage />
        </CompareProvider>
      </MemoryRouter>
    );

    fireEvent.click(screen.getByRole('button', { name: /افزودن Product A unique name به مقایسه/ }));
    fireEvent.click(screen.getByRole('button', { name: /افزودن Product B unique name به مقایسه/ }));
    await vi.waitFor(() => expect(getProduct).toHaveBeenCalledWith('product-b', expect.any(AbortSignal)));
    failedB.reject(new Error('B detail unavailable'));

    const table = await screen.findByRole('table');
    await screen.findByRole('alert');
    const headerRow = table.querySelector('thead tr');
    if (!(headerRow instanceof HTMLElement)) throw new Error('Compare table header row is missing.');
    const headers = within(headerRow).getAllByRole('columnheader');
    const aColumn = headers.findIndex((header) => header.textContent === 'Product A unique name');
    expect(aColumn).toBeGreaterThan(0);

    const unitRow = within(table).getByRole('row', { name: /unit-A-detail/ });
    const unitCells = within(unitRow).getAllByRole('cell');
    expect(unitCells[aColumn - 1]?.textContent).toBe('unit-A-detail');
  });

  it('does not reload the other product details when one comparison column is removed', async () => {
    getProduct.mockImplementation((id: string) => Promise.resolve(product(id, `Product ${id}`, `unit-${id}`)));

    render(
      <MemoryRouter>
        <CompareProvider>
          <ImageActions productId="product-a" productName="Product A" />
          <ImageActions productId="product-b" productName="Product B" />
          <ImageActions productId="product-c" productName="Product C" />
          <ComparePage />
        </CompareProvider>
      </MemoryRouter>
    );

    fireEvent.click(screen.getByRole('button', { name: /افزودن Product A به مقایسه/ }));
    fireEvent.click(screen.getByRole('button', { name: /افزودن Product B به مقایسه/ }));
    fireEvent.click(screen.getByRole('button', { name: /افزودن Product C به مقایسه/ }));

    const table = await screen.findByRole('table');
    await screen.findByText('unit-product-a');
    await screen.findByText('unit-product-b');
    await screen.findByText('unit-product-c');
    const countFor = (id: string) => getProduct.mock.calls.filter(([requestedId]) => requestedId === id).length;
    const beforeA = countFor('product-a');
    const beforeC = countFor('product-c');

    const headerRow = table.querySelector('thead tr');
    if (!(headerRow instanceof HTMLElement)) throw new Error('Compare table header row is missing.');
    const headers = within(headerRow).getAllByRole('columnheader');
    const bColumn = headers.findIndex((header) => header.textContent === 'Product product-b');
    expect(bColumn).toBeGreaterThan(0);

    const removeRow = within(table).getByRole('row', { name: /حذف/ });
    const removeCells = within(removeRow).getAllByRole('cell');
    const bCell = removeCells[bColumn - 1];
    if (!bCell) throw new Error('Remove cell for product B is missing.');
    fireEvent.click(within(bCell).getByRole('button'));

    await vi.waitFor(() => expect(within(table).queryByRole('columnheader', { name: 'Product product-b' })).toBeNull());
    expect(within(table).getByText('unit-product-a')).toBeTruthy();
    expect(within(table).getByText('unit-product-c')).toBeTruthy();
    expect(countFor('product-a')).toBe(beforeA);
    expect(countFor('product-c')).toBe(beforeC);
  });

  it('associates each comparison value with its product and feature headers', async () => {
    const first = { ...product('product-a', 'Product A', 'same unit'), price: 1250 };
    const second = { ...product('product-b', 'Product B', 'same unit'), price: 1250 };
    getProduct.mockImplementation((id: string) => Promise.resolve(id === 'product-a' ? first : second));

    render(
      <MemoryRouter>
        <CompareProvider>
          <ImageActions productId="product-a" productName="Product A" />
          <ImageActions productId="product-b" productName="Product B" />
          <ComparePage />
        </CompareProvider>
      </MemoryRouter>
    );

    fireEvent.click(screen.getByRole('button', { name: /افزودن Product A به مقایسه/ }));
    fireEvent.click(screen.getByRole('button', { name: /افزودن Product B به مقایسه/ }));
    const table = await screen.findByRole('table');
    await screen.findAllByText('same unit');

    const productHeaders = Array.from(table.querySelectorAll('thead th')).slice(1);
    expect(productHeaders.map((header) => header.textContent)).toEqual(['Product A', 'Product B']);
    expect(productHeaders.every((header) => header.getAttribute('scope') === 'col')).toBe(true);

    const featureRows = Array.from(table.querySelectorAll('tbody tr')).slice(0, 2);
    expect(featureRows).toHaveLength(2);
    for (const row of featureRows) {
      const featureHeader = row.querySelector(':scope > th');
      const values = Array.from(row.querySelectorAll(':scope > td'));
      expect(featureHeader?.getAttribute('scope')).toBe('row');
      expect(values).toHaveLength(2);
      for (let index = 0; index < values.length; index += 1) {
        expect(productHeaders[index]?.getAttribute('scope')).toBe('col');
        expect(featureHeader?.textContent).toBeTruthy();
        expect(values[index]?.textContent).toBeTruthy();
      }
    }
    expect(featureRows[1]?.querySelectorAll(':scope > td')[0]?.textContent).toBe('same unit');
    expect(featureRows[1]?.querySelectorAll(':scope > td')[1]?.textContent).toBe('same unit');
  });

  it('moves focus to product C when the focused middle-column remove button removes product B', async () => {
    getProduct.mockImplementation((id: string) => Promise.resolve(product(id, `Product ${id}`, `unit-${id}`)));

    render(
      <MemoryRouter>
        <CompareProvider>
          <ImageActions productId="product-a" productName="Product A" />
          <ImageActions productId="product-b" productName="Product B" />
          <ImageActions productId="product-c" productName="Product C" />
          <ComparePage />
        </CompareProvider>
      </MemoryRouter>
    );

    fireEvent.click(screen.getByRole('button', { name: /افزودن Product A به مقایسه/ }));
    fireEvent.click(screen.getByRole('button', { name: /افزودن Product B به مقایسه/ }));
    fireEvent.click(screen.getByRole('button', { name: /افزودن Product C به مقایسه/ }));
    const table = await screen.findByRole('table');
    await screen.findByText('unit-product-c');

    const headers = Array.from(table.querySelectorAll('thead th'));
    const bColumn = headers.findIndex((header) => header.textContent === 'Product product-b');
    const cColumn = headers.findIndex((header) => header.textContent === 'Product product-c');
    const removeRow = within(table).getByRole('row', { name: /حذف/ });
    const cells = within(removeRow).getAllByRole('cell');
    const removeB = within(cells[bColumn - 1]!).getByRole('button', { name: 'حذف' });
    const removeC = within(cells[cColumn - 1]!).getByRole('button', { name: 'حذف' });

    removeB.focus();
    expect(document.activeElement).toBe(removeB);
    fireEvent.click(removeB);

    await vi.waitFor(() => expect(document.activeElement).toBe(removeC));
  });

  it('moves focus to the empty-state title when the focused only-column remove button is activated', async () => {
    getProduct.mockImplementation((id: string) => Promise.resolve(product(id, 'Product A', 'unit-A')));

    render(
      <MemoryRouter>
        <CompareProvider>
          <ImageActions productId="product-a" productName="Product A" />
          <ComparePage />
        </CompareProvider>
      </MemoryRouter>
    );

    fireEvent.click(screen.getByRole('button', { name: /افزودن Product A به مقایسه/ }));
    const table = await screen.findByRole('table');
    await screen.findByText('unit-A');
    const remove = within(within(table).getByRole('row', { name: /حذف/ })).getByRole('button', { name: 'حذف' });
    remove.focus();
    expect(document.activeElement).toBe(remove);
    fireEvent.click(remove);

    const emptyTitle = await screen.findByRole('heading', { name: 'محصولی برای مقایسه انتخاب نشده است.' });
    await vi.waitFor(() => expect(document.activeElement).toBe(emptyTitle));
  });
});
