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
});
