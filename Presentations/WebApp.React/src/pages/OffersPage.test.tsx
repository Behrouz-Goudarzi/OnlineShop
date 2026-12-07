import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import { OffersPage } from './OffersPage';

vi.mock('../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));

const listProductsMock = vi.mocked(listProducts);

function renderOffers() {
  return render(
    <MemoryRouter>
      <OffersPage />
    </MemoryRouter>
  );
}

describe('Storefront OffersPage', () => {
  beforeEach(() => {
    listProductsMock.mockResolvedValue({ items: [] } as Awaited<ReturnType<typeof listProducts>>);
  });

  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('shows the empty offers message after a successful empty product response', async () => {
    renderOffers();

    expect(await screen.findByText('در میان کالاهای بررسی‌شده، پیشنهاد ویژه‌ای پیدا نشد')).toBeTruthy();
    expect(screen.getByText('به‌زودی تخفیف‌های تازه اضافه می‌شود.')).toBeTruthy();
  });
});
