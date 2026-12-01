import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { Product } from '../api/types';

const actions = vi.hoisted(() => ({ getCart: vi.fn(), addItem: vi.fn() }));
const queue = vi.hoisted(() => ({
  countQueuedCartAdds: vi.fn(), enqueueCartAdd: vi.fn(), listQueuedCartAdds: vi.fn(),
  markQueuedCartAddRejected: vi.fn(), removeQueuedCartAdd: vi.fn(), requestCartQueueSync: vi.fn()
}));

vi.mock('../api/resources/cart/actions/getCart', () => ({ getCart: actions.getCart }));
vi.mock('../api/resources/cart/actions/addItem', () => ({ addItem: actions.addItem }));
vi.mock('../api/resources/cart/actions/setQuantity', () => ({ setQuantity: vi.fn() }));
vi.mock('../api/resources/cart/actions/removeItem', () => ({ removeItem: vi.fn() }));
vi.mock('../pwa/cartQueue', () => queue);

import { CartProvider, useCart } from './CartProvider';

const emptyCart = { items: [], subtotal: 0, deliveryFee: 0, discount: 0, total: 0, currency: 'IRR' };
const product = { id: 'product-1', quantityPolicy: { byWeight: false, minimumQuantity: 1 } } as Product;

function CartAddHarness() {
  const cart = useCart();
  return <button onClick={() => void cart.add(product).then((result) => document.body.setAttribute('data-add-result', String(result)))}>افزودن</button>;
}

describe('CartProvider offline additions', () => {
  beforeEach(() => {
    actions.getCart.mockResolvedValue(emptyCart);
    actions.addItem.mockReset();
    queue.countQueuedCartAdds.mockResolvedValue(0);
    queue.enqueueCartAdd.mockResolvedValue(1);
    queue.requestCartQueueSync.mockResolvedValue(false);
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: false });
  });

  afterEach(() => {
    cleanup();
    document.body.removeAttribute('data-add-result');
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
  });

  it('queues the client operation key and reports that the addition is pending', async () => {
    queue.countQueuedCartAdds.mockResolvedValue(1);
    render(<CartProvider><CartAddHarness /></CartProvider>);
    fireEvent.click(screen.getByRole('button', { name: 'افزودن' }));

    await waitFor(() => expect(document.body.getAttribute('data-add-result')).toBe('queued'));
    expect(queue.enqueueCartAdd).toHaveBeenCalledWith(expect.objectContaining({
      id: expect.any(String), productId: 'product-1', quantity: 1
    }));
    expect(actions.addItem).not.toHaveBeenCalled();
  });
});
