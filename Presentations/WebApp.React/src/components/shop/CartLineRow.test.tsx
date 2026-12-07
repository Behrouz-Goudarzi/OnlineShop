import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import type { CartLine } from '../../api/types';
import { CartLineRow } from './CartLineRow';

const cartMock = vi.hoisted(() => ({ busy: false, setQuantity: vi.fn(), remove: vi.fn(), cart: { currency: 'TOM' } }));
vi.mock('../../state/CartProvider', () => ({ useCart: () => cartMock }));

const sampleLine: CartLine = {
  id: 'line-1', quantity: 1000, lineTotal: 42000, discount: 0, discountPercent: 0,
  product: {
    id: 'rice-1', name: 'برنج هاشمی', categoryId: 'rice', unit: 'گرم', price: 42000, currency: 'TOM',
    imageUrl: '', description: '', available: true, stockQuantity: 1000,
    quantityPolicy: { byWeight: true, minimumQuantity: 250, step: 250, maximumQuantity: 2000 }
  }
};

describe('CartLineRow', () => {
  beforeEach(() => { cartMock.busy = false; cartMock.setQuantity.mockReset().mockResolvedValue(true); cartMock.remove.mockReset().mockResolvedValue(true); });
  afterEach(cleanup);

  it('uses read-only quantity and never offers an increment above stock', () => {
    render(<MemoryRouter><CartLineRow line={sampleLine} /></MemoryRouter>);
    expect(screen.queryByRole('spinbutton')).toBeNull();
    expect(screen.getByText('۱ کیلوگرم')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'افزایش برنج هاشمی' }).hasAttribute('disabled')).toBe(true);
  });

  it('updates quantity with a step and announces completion', async () => {
    render(<MemoryRouter><CartLineRow line={sampleLine} /></MemoryRouter>);
    fireEvent.click(screen.getByRole('button', { name: 'کاهش برنج هاشمی' }));
    expect(cartMock.setQuantity).toHaveBeenCalledWith('line-1', 750);
    expect(await screen.findByText('مقدار به ۷۵۰ گرم تغییر کرد.', { selector: '[role="status"]' })).toBeTruthy();
  });

  it('routes removal through the shared cart command', () => {
    render(<MemoryRouter><CartLineRow line={sampleLine} compact /></MemoryRouter>);
    fireEvent.click(screen.getByRole('button', { name: 'حذف برنج هاشمی از سبد' }));
    expect(cartMock.remove).toHaveBeenCalledWith('line-1');
  });
});
