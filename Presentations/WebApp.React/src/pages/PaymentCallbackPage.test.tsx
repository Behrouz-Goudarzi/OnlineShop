import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, waitFor } from '@testing-library/react';
import type { CartSnapshot, Product } from '../api/types';

const api = vi.hoisted(() => ({ getCart: vi.fn(), removeItem: vi.fn(), confirmPayment: vi.fn() }));
const queue = vi.hoisted(() => ({
  countQueuedCartAdds: vi.fn(), enqueueCartAdd: vi.fn(), listQueuedCartAdds: vi.fn(),
  markQueuedCartAddRejected: vi.fn(), removeQueuedCartAdd: vi.fn(), requestCartQueueSync: vi.fn()
}));

vi.mock('../api/resources/cart/actions/getCart', () => ({ getCart: api.getCart }));
vi.mock('../api/resources/cart/actions/removeItem', () => ({ removeItem: api.removeItem }));
vi.mock('../api/resources/cart/actions/addItem', () => ({ addItem: vi.fn() }));
vi.mock('../api/resources/cart/actions/setQuantity', () => ({ setQuantity: vi.fn() }));
vi.mock('../api/resources/payments/actions/confirmPayment', () => ({ confirmPayment: api.confirmPayment }));
vi.mock('../pwa/cartQueue', () => queue);

import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { PaymentCallbackPage } from './PaymentCallbackPage';
import { CartProvider, useCart } from '../state/CartProvider';

function snapshot(...lines: Array<{ productId: string; quantity: number }>): CartSnapshot {
  return {
    items: lines.map(({ productId, quantity }) => ({
      id: `line-${productId}`,
      product: { id: productId, quantityPolicy: { byWeight: false } } as Product,
      quantity,
      lineTotal: 0,
      discount: 0,
      discountPercent: 0
    })),
    subtotal: 0,
    deliveryFee: 0,
    discount: 0,
    total: 0,
    currency: 'IRR'
  };
}

function CartProbe() {
  const { cart } = useCart();
  return <output aria-label="cart-lines">{cart.items.map((line) => `${line.product.id}:${line.quantity}`).join(',')}</output>;
}

function renderPaymentCallback() {
  return render(
    <MemoryRouter initialEntries={['/payment/callback?token=payment-a&status=ok&sig=signed']}>
      <CartProvider>
        <CartProbe />
        <Routes><Route path="/payment/callback" element={<PaymentCallbackPage />} /></Routes>
      </CartProvider>
    </MemoryRouter>
  );
}

describe('PaymentCallbackPage cart behavior', () => {
  beforeEach(() => {
    api.confirmPayment.mockResolvedValue({ orderId: 'order-a', paymentId: 'payment-a', status: 'paid', alreadySettled: false });
    api.removeItem.mockReset();
    queue.countQueuedCartAdds.mockResolvedValue(0);
    queue.enqueueCartAdd.mockResolvedValue(1);
    queue.listQueuedCartAdds.mockResolvedValue([]);
    queue.requestCartQueueSync.mockResolvedValue(false);
  });

  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('refreshes the current cart after payment and preserves concurrent item and quantity changes', async () => {
    api.getCart.mockReset()
      .mockResolvedValueOnce(snapshot({ productId: 'product-a', quantity: 1 }))
      .mockResolvedValueOnce(snapshot({ productId: 'product-a', quantity: 2 }, { productId: 'product-b', quantity: 1 }))
      .mockResolvedValueOnce(snapshot({ productId: 'product-a', quantity: 2 }, { productId: 'product-b', quantity: 1 }))
      .mockResolvedValueOnce(snapshot({ productId: 'product-a', quantity: 2 }, { productId: 'product-b', quantity: 1 }));

    renderPaymentCallback();
    expect(await screen.findByRole('heading', { name: 'پرداخت با موفقیت انجام شد' })).toBeTruthy();
    await waitFor(() => expect(screen.getByLabelText('cart-lines').textContent).toContain('product-a:2,product-b:1'));
    cleanup();

    renderPaymentCallback();
    expect(await screen.findByRole('heading', { name: 'پرداخت با موفقیت انجام شد' })).toBeTruthy();
    await waitFor(() => expect(screen.getByLabelText('cart-lines').textContent).toContain('product-a:2,product-b:1'));
    expect(api.confirmPayment).toHaveBeenCalledTimes(2);
    expect(api.getCart).toHaveBeenCalledTimes(4);
    expect(api.removeItem).not.toHaveBeenCalled();
  });

  it('keeps the payment-success page when refreshing the cart fails', async () => {
    api.getCart.mockReset()
      .mockResolvedValueOnce(snapshot({ productId: 'product-a', quantity: 1 }))
      .mockRejectedValueOnce(new TypeError('offline'));

    render(
      <MemoryRouter initialEntries={['/payment/callback?token=payment-a&status=ok&sig=signed']}>
        <CartProvider>
          <CartProbe />
          <Routes><Route path="/payment/callback" element={<PaymentCallbackPage />} /></Routes>
        </CartProvider>
      </MemoryRouter>
    );

    expect(await screen.findByRole('heading', { name: 'پرداخت با موفقیت انجام شد' })).toBeTruthy();
    expect(screen.getByText(/پرداخت موفق بود، اما سبد تازه نشد\./).textContent)
      .toContain('پرداخت موفق بود، اما سبد تازه نشد.');
    expect(screen.queryByRole('heading', { name: 'تأیید پرداخت ممکن نشد' })).toBeNull();
    expect(api.removeItem).not.toHaveBeenCalled();
  });

  it('does not clear a newer payment intent when an older callback completes', async () => {
    api.getCart.mockReset().mockResolvedValue(snapshot());
    window.sessionStorage.setItem('payment-intent:order-a:channel-a',
      JSON.stringify({ key: 'key-a', paymentId: 'payment-a' }));
    window.sessionStorage.setItem('payment-intent:order-b:channel-a',
      JSON.stringify({ key: 'key-b', paymentId: 'payment-b' }));

    renderPaymentCallback();

    expect(await screen.findByRole('heading', { name: 'پرداخت با موفقیت انجام شد' })).toBeTruthy();
    expect(window.sessionStorage.getItem('payment-intent:order-a:channel-a')).toBeNull();
    expect(JSON.parse(window.sessionStorage.getItem('payment-intent:order-b:channel-a') ?? '{}').key).toBe('key-b');
  });
});
