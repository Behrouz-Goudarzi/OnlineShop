import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import type { CartSnapshot, PaymentCallbackResult, Product } from '../api/types';

const api = vi.hoisted(() => ({ getCart: vi.fn(), removeItem: vi.fn(), confirmPayment: vi.fn() }));
const queue = vi.hoisted(() => ({
  countQueuedCartAdds: vi.fn(), enqueueCartAdd: vi.fn(), listQueuedCartAdds: vi.fn(),
  markQueuedCartAddRejected: vi.fn(), removeQueuedCartAdd: vi.fn(), requestCartQueueSync: vi.fn()
}));
const tokenStorage = vi.hoisted(() => ({ readSession: vi.fn(() => null), writeSession: vi.fn() }));

vi.mock('../api/resources/cart/actions/getCart', () => ({ getCart: api.getCart }));
vi.mock('../api/resources/cart/actions/removeItem', () => ({ removeItem: api.removeItem }));
vi.mock('../api/resources/cart/actions/addItem', () => ({ addItem: vi.fn() }));
vi.mock('../api/resources/cart/actions/setQuantity', () => ({ setQuantity: vi.fn() }));
vi.mock('../api/resources/payments/actions/confirmPayment', () => ({ confirmPayment: api.confirmPayment }));
vi.mock('../pwa/cartQueue', () => queue);
vi.mock('../auth/tokenStorage', () => tokenStorage);

import { MemoryRouter, Route, Routes, useNavigate } from 'react-router-dom';
import { PaymentCallbackPage } from './PaymentCallbackPage';
import { CartProvider, useCart } from '../state/CartProvider';
import { AuthProvider } from '../auth/AuthProvider';

function CartTestProviders({ children }: { children: React.ReactNode }) {
  return <AuthProvider><CartProvider>{children}</CartProvider></AuthProvider>;
}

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
  return (
    <>
      <output aria-label="cart-lines">{cart.items.map((line) => `${line.product.id}:${line.quantity}`).join(',')}</output>
      <output aria-label="cart-line-identities">
        {cart.items.map((line) => `${line.id}:${line.product.id}:${line.quantity}`).join(',')}
      </output>
    </>
  );
}

function CallbackNavigation() {
  const navigate = useNavigate();
  return (
    <>
      <button type="button" onClick={() => navigate('/orders')}>Leave callback</button>
      <button type="button" onClick={() => navigate('/payment/callback?token=payment-a&status=ok&sig=signed')}>Reopen callback</button>
      <Routes>
        <Route path="/payment/callback" element={<PaymentCallbackPage />} />
        <Route path="/orders" element={<p>Other page</p>} />
      </Routes>
    </>
  );
}

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((complete, fail) => { resolve = complete; reject = fail; });
  return { promise, resolve, reject };
}

function renderPaymentCallback() {
  return render(
    <MemoryRouter initialEntries={['/payment/callback?token=payment-a&status=ok&sig=signed']}>
      <CartTestProviders>
        <CartProbe />
        <Routes><Route path="/payment/callback" element={<PaymentCallbackPage />} /></Routes>
      </CartTestProviders>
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
        <CartTestProviders>
          <CartProbe />
          <Routes><Route path="/payment/callback" element={<PaymentCallbackPage />} /></Routes>
        </CartTestProviders>
      </MemoryRouter>
    );

    expect(await screen.findByRole('heading', { name: 'پرداخت با موفقیت انجام شد' })).toBeTruthy();
    expect(screen.getByText(/پرداخت موفق بود، اما سبد تازه نشد\./).textContent)
      .toContain('پرداخت موفق بود، اما سبد تازه نشد.');
    expect(screen.queryByRole('heading', { name: 'تأیید پرداخت ممکن نشد' })).toBeNull();
    expect(api.removeItem).not.toHaveBeenCalled();
  });

  it('reports an unknown payment outcome when the callback request times out', async () => {
    api.getCart.mockReset().mockResolvedValue(snapshot());
    api.confirmPayment.mockRejectedValueOnce(new TypeError('network timeout'));

    renderPaymentCallback();

    expect(await screen.findByText('نتیجهٔ پرداخت هنوز مشخص نیست. برای اطلاع از وضعیت، سفارش‌های خود را بررسی کنید.')).toBeTruthy();
    expect(screen.queryByText(/پرداخت با موفقیت انجام شد/)).toBeNull();
    expect(screen.queryByText(/پرداخت انجام نشد/)).toBeNull();
    expect(screen.queryByText(/در حال تأیید پرداخت/)).toBeNull();
    expect(api.confirmPayment).toHaveBeenCalledTimes(1);
  });

  it('keeps an explicit failed callback result distinct from a timeout', async () => {
    api.getCart.mockReset().mockResolvedValue(snapshot());
    api.confirmPayment.mockResolvedValue({ orderId: 'order-a', paymentId: 'payment-a', status: 'failed', alreadySettled: false });

    renderPaymentCallback();

    expect(await screen.findByRole('heading', { name: 'پرداخت انجام نشد' })).toBeTruthy();
    expect(screen.queryByText('نتیجهٔ پرداخت هنوز مشخص نیست. برای اطلاع از وضعیت، سفارش‌های خود را بررسی کنید.')).toBeNull();
  });

  it('does not show payment success while the same callback is reopened before its response', async () => {
    api.getCart.mockReset().mockResolvedValue(snapshot());
    const confirmation = deferred<{ orderId: string; paymentId: string; status: string; alreadySettled: boolean }>();
    api.confirmPayment.mockReturnValue(confirmation.promise);
    render(
      <MemoryRouter initialEntries={['/payment/callback?token=payment-a&status=ok&sig=signed']}>
        <CartTestProviders>
          <CallbackNavigation />
        </CartTestProviders>
      </MemoryRouter>
    );

    expect(await screen.findByRole('heading', { name: 'در حال تأیید پرداخت' })).toBeTruthy();
    expect(screen.queryByText(/پرداخت با موفقیت انجام شد/)).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Leave callback' }));
    expect(await screen.findByText('Other page')).toBeTruthy();
    fireEvent.click(screen.getByRole('button', { name: 'Reopen callback' }));
    expect(await screen.findByRole('heading', { name: 'در حال تأیید پرداخت' })).toBeTruthy();
    expect(screen.queryByText(/پرداخت با موفقیت انجام شد/)).toBeNull();

    await act(async () => confirmation.reject(new TypeError('network timeout')));

    expect(await screen.findByText('نتیجهٔ پرداخت هنوز مشخص نیست. برای اطلاع از وضعیت، سفارش‌های خود را بررسی کنید.')).toBeTruthy();
    expect(screen.queryByText(/پرداخت با موفقیت انجام شد/)).toBeNull();
    expect(screen.queryByRole('heading', { name: 'در حال تأیید پرداخت' })).toBeNull();
  });

  it('preserves the loaded cart contents when payment confirmation times out', async () => {
    api.getCart.mockReset().mockResolvedValue(snapshot(
      { productId: 'product-rice', quantity: 3 },
      { productId: 'product-tea', quantity: 1 }
    ));
    const confirmation = deferred<{ orderId: string; paymentId: string; status: string; alreadySettled: boolean }>();
    api.confirmPayment.mockReturnValue(confirmation.promise);
    render(
      <MemoryRouter initialEntries={['/orders']}>
        <CartTestProviders>
          <CartProbe />
          <CallbackNavigation />
        </CartTestProviders>
      </MemoryRouter>
    );

    const originalCart = 'line-product-rice:product-rice:3,line-product-tea:product-tea:1';
    expect((await screen.findByLabelText('cart-line-identities')).textContent).toBe(originalCart);
    fireEvent.click(screen.getByRole('button', { name: 'Reopen callback' }));
    expect(await screen.findByRole('heading', { name: 'در حال تأیید پرداخت' })).toBeTruthy();

    await act(async () => confirmation.reject(new TypeError('network timeout')));

    expect(await screen.findByText('نتیجهٔ پرداخت هنوز مشخص نیست. برای اطلاع از وضعیت، سفارش‌های خود را بررسی کنید.')).toBeTruthy();
    expect(screen.getByLabelText('cart-line-identities').textContent).toBe(originalCart);
  });

  it('returns to the orders list without exposing a detail link when the callback has no order id', async () => {
    api.getCart.mockReset().mockResolvedValue(snapshot());
    api.confirmPayment.mockResolvedValue({
      paymentId: 'payment-a', status: 'paid', alreadySettled: false
    } as PaymentCallbackResult);
    render(
      <MemoryRouter initialEntries={['/payment/callback?token=payment-a&status=ok&sig=signed']}>
        <CartTestProviders>
          <CartProbe />
          <Routes>
            <Route path="/payment/callback" element={<PaymentCallbackPage />} />
            <Route path="/orders" element={<p>Orders list route</p>} />
          </Routes>
        </CartTestProviders>
      </MemoryRouter>
    );

    expect(await screen.findByRole('heading', { name: 'پرداخت با موفقیت انجام شد' })).toBeTruthy();
    expect(screen.queryByText(/شماره سفارش/)).toBeNull();
    expect(screen.queryByRole('link', { name: /جزئیات سفارش/ })).toBeNull();
    const ordersLink = screen.getByRole('link', { name: 'پیگیری سفارش‌ها' });
    fireEvent.click(ordersLink);
    expect(await screen.findByText('Orders list route')).toBeTruthy();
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
