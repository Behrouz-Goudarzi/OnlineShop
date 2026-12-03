import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError } from '../api/errors';
import type { CartLine, CartSnapshot, Product } from '../api/types';

const actions = vi.hoisted(() => ({ getCart: vi.fn(), addItem: vi.fn(), setQuantity: vi.fn(), removeItem: vi.fn() }));
const cartIdentity = vi.hoisted(() => ({ getCartId: vi.fn() }));
const queue = vi.hoisted(() => ({
  countQueuedCartAdds: vi.fn(), enqueueCartAdd: vi.fn(), listQueuedCartAdds: vi.fn(),
  markQueuedCartAddRejected: vi.fn(), removeQueuedCartAdd: vi.fn(), requestCartQueueSync: vi.fn()
}));

vi.mock('../api/resources/cart/actions/getCart', () => ({ getCart: actions.getCart }));
vi.mock('../api/resources/cart/actions/addItem', () => ({ addItem: actions.addItem }));
vi.mock('../api/cartId', () => ({ getCartId: cartIdentity.getCartId }));
vi.mock('../api/resources/cart/actions/setQuantity', () => ({ setQuantity: actions.setQuantity }));
vi.mock('../api/resources/cart/actions/removeItem', () => ({ removeItem: actions.removeItem }));
vi.mock('../pwa/cartQueue', () => queue);

import { CartProvider, useCart } from './CartProvider';

const emptyCart = { items: [], subtotal: 0, deliveryFee: 0, discount: 0, total: 0, currency: 'IRR' };
const product = { id: 'product-1', quantityPolicy: { byWeight: false, minimumQuantity: 1 } } as Product;

function CartAddHarness() {
  const cart = useCart();
  return <>
    <output data-testid="cart-state">{`${cart.cart.items.map((line) => line.product.name).join(',')}|${cart.cart.subtotal}|${cart.cart.total}`}</output>
    <output data-testid="sync-state">{`${cart.pendingSyncCount}|${cart.syncNotice ?? ''}`}</output>
    <button onClick={() => void cart.add(product).then((result) => document.body.setAttribute('data-add-result', String(result)))}>افزودن</button>
    <button onClick={() => void cart.refresh()}>بازخوانی سبد</button>
    <button onClick={() => void cart.setQuantity('line-cart-X', 2)}>تغییر تعداد</button>
    <button onClick={() => void cart.remove('line-cart-X')}>حذف کالا</button>
  </>;
}

function makeCart(name: string, amount: number): CartSnapshot {
  const line = { id: `line-${name}`, product: { id: name, name } as Product, quantity: 1, lineTotal: amount } as CartLine;
  return { items: [line], subtotal: amount, deliveryFee: 0, discount: 0, total: amount, currency: 'IRR' };
}

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((complete) => { resolve = complete; });
  return { promise, resolve };
}

describe('CartProvider offline additions', () => {
  beforeEach(() => {
    actions.getCart.mockResolvedValue(emptyCart);
    actions.addItem.mockReset();
    actions.setQuantity.mockReset();
    actions.removeItem.mockReset();
    cartIdentity.getCartId.mockReturnValue('cart-A');
    queue.countQueuedCartAdds.mockResolvedValue(0);
    queue.countQueuedCartAdds.mockClear();
    queue.enqueueCartAdd.mockReset().mockResolvedValue(1);
    queue.listQueuedCartAdds.mockReset().mockResolvedValue([]);
    queue.markQueuedCartAddRejected.mockReset();
    queue.removeQueuedCartAdd.mockReset();
    queue.requestCartQueueSync.mockReset().mockResolvedValue(false);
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

  it('keeps the cart ID captured when an offline add waits behind another cart operation', async () => {
    let resolveInitialLoad!: (cart: typeof emptyCart) => void;
    actions.getCart.mockReturnValueOnce(new Promise<typeof emptyCart>((resolve) => { resolveInitialLoad = resolve; }));
    queue.countQueuedCartAdds.mockResolvedValue(1);
    render(<CartProvider><CartAddHarness /></CartProvider>);

    fireEvent.click(screen.getByRole('button', { name: 'افزودن' }));
    cartIdentity.getCartId.mockReturnValue('cart-B');
    resolveInitialLoad(emptyCart);

    await waitFor(() => expect(document.body.getAttribute('data-add-result')).toBe('queued'));
    expect(queue.enqueueCartAdd).toHaveBeenCalledWith(expect.objectContaining({
      id: expect.any(String), cartId: 'cart-A', productId: 'product-1', quantity: 1
    }));
  });

  it('keeps the captured cart ID and idempotency key through TypeError queueing and immediate fallback', async () => {
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
    queue.countQueuedCartAdds.mockResolvedValue(0);
    actions.addItem.mockImplementationOnce(async () => {
      cartIdentity.getCartId.mockReturnValue('cart-B');
      throw new TypeError('Network response was lost.');
    }).mockResolvedValue(emptyCart);
    render(<CartProvider><CartAddHarness /></CartProvider>);

    fireEvent.click(screen.getByRole('button', { name: 'افزودن' }));

    await waitFor(() => expect(document.body.getAttribute('data-add-result')).toBe('added'));
    const firstCall = actions.addItem.mock.calls[0];
    expect(firstCall).toHaveLength(4);
    expect(firstCall?.[3]).toBe('cart-A');
    expect(queue.enqueueCartAdd).toHaveBeenCalledWith({
      id: firstCall?.[2], cartId: 'cart-A', productId: 'product-1', quantity: 1
    });
    expect(actions.addItem).toHaveBeenNthCalledWith(2, 'product-1', 1, firstCall?.[2], 'cart-A');
  });

  it('does not publish a delayed initial add snapshot after the active cart changes', async () => {
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
    const addResponse = deferred<CartSnapshot>();
    const refreshedCartY = deferred<CartSnapshot>();
    const cartY = makeCart('cart-Y-product', 250);
    const cartX = makeCart('cart-X-product', 100);
    cartIdentity.getCartId.mockReturnValue('cart-X');
    actions.getCart.mockResolvedValueOnce(cartX).mockReturnValueOnce(refreshedCartY.promise);
    actions.addItem.mockReturnValueOnce(addResponse.promise);
    render(<CartProvider><CartAddHarness /></CartProvider>);
    await waitFor(() => expect(screen.getByTestId('cart-state').textContent).toBe('cart-X-product|100|100'));

    fireEvent.click(screen.getByRole('button', { name: 'افزودن' }));
    await waitFor(() => expect(actions.addItem).toHaveBeenCalledWith('product-1', 1, expect.any(String), 'cart-X'));
    cartIdentity.getCartId.mockReturnValue('cart-Y');
    fireEvent.click(screen.getByRole('button', { name: 'بازخوانی سبد' }));
    expect(screen.getByTestId('cart-state').textContent).toBe('|0|0');
    await waitFor(() => expect(queue.countQueuedCartAdds).toHaveBeenCalledWith('cart-Y'));

    addResponse.resolve(cartX);
    await waitFor(() => expect(document.body.getAttribute('data-add-result')).toBe('added'));
    await waitFor(() => expect(actions.getCart).toHaveBeenCalledTimes(2));
    expect(screen.getByTestId('cart-state').textContent).toBe('|0|0');
    refreshedCartY.resolve(cartY);
    await waitFor(() => expect(screen.getByTestId('cart-state').textContent).toBe('cart-Y-product|250|250'));
  });

  it('removes a successfully completed fallback add but does not publish its stale snapshot', async () => {
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
    const fallbackResponse = deferred<CartSnapshot>();
    const refreshedCartY = deferred<CartSnapshot>();
    const cartY = makeCart('cart-Y-product', 250);
    const cartX = makeCart('cart-X-product', 100);
    cartIdentity.getCartId.mockReturnValue('cart-X');
    actions.getCart.mockResolvedValueOnce(cartX).mockReturnValueOnce(refreshedCartY.promise);
    actions.addItem.mockImplementationOnce(async () => { throw new TypeError('Network response was lost.'); })
      .mockReturnValueOnce(fallbackResponse.promise);
    render(<CartProvider><CartAddHarness /></CartProvider>);
    await waitFor(() => expect(screen.getByTestId('cart-state').textContent).toBe('cart-X-product|100|100'));

    fireEvent.click(screen.getByRole('button', { name: 'افزودن' }));
    await waitFor(() => expect(actions.addItem).toHaveBeenCalledTimes(2));
    expect(actions.addItem).toHaveBeenNthCalledWith(1, 'product-1', 1, expect.any(String), 'cart-X');
    expect(actions.addItem.mock.calls[1]?.[3]).toBe('cart-X');
    cartIdentity.getCartId.mockReturnValue('cart-Y');
    fireEvent.click(screen.getByRole('button', { name: 'بازخوانی سبد' }));
    expect(screen.getByTestId('cart-state').textContent).toBe('|0|0');

    fallbackResponse.resolve(cartX);
    await waitFor(() => expect(document.body.getAttribute('data-add-result')).toBe('added'));
    expect(queue.removeQueuedCartAdd).toHaveBeenCalledWith(actions.addItem.mock.calls[0]?.[2]);
    expect(actions.addItem).toHaveBeenCalledTimes(2);
    await waitFor(() => expect(actions.getCart).toHaveBeenCalledTimes(2));
    expect(screen.getByTestId('cart-state').textContent).toBe('|0|0');
    refreshedCartY.resolve(cartY);
    await waitFor(() => expect(screen.getByTestId('cart-state').textContent).toBe('cart-Y-product|250|250'));
  });

  it('continues to display a successful add snapshot when its cart remains active', async () => {
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
    const cartX = makeCart('cart-X-product', 100);
    cartIdentity.getCartId.mockReturnValue('cart-X');
    actions.getCart.mockResolvedValue(cartX);
    actions.addItem.mockResolvedValue(cartX);
    render(<CartProvider><CartAddHarness /></CartProvider>);

    fireEvent.click(screen.getByRole('button', { name: 'افزودن' }));

    await waitFor(() => expect(document.body.getAttribute('data-add-result')).toBe('added'));
    expect(screen.getByTestId('cart-state').textContent).toBe('cart-X-product|100|100');
  });

  it('keeps a delayed quantity mutation on its captured cart and loads the newly active cart', async () => {
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
    const mutation = deferred<CartSnapshot>();
    const yRead = deferred<CartSnapshot>();
    const cartX = makeCart('cart-X-product', 100);
    const cartY = makeCart('cart-Y-product', 250);
    actions.getCart.mockResolvedValueOnce(cartX).mockReturnValueOnce(yRead.promise);
    actions.setQuantity.mockReturnValue(mutation.promise);
    cartIdentity.getCartId.mockReturnValue('cart-X');
    render(<CartProvider><CartAddHarness /></CartProvider>);
    await waitFor(() => expect(screen.getByTestId('cart-state').textContent).toBe('cart-X-product|100|100'));

    fireEvent.click(screen.getByRole('button', { name: 'تغییر تعداد' }));
    await waitFor(() => expect(actions.setQuantity).toHaveBeenCalledWith('line-cart-X', 2, 'cart-X'));
    cartIdentity.getCartId.mockReturnValue('cart-Y');
    fireEvent.click(screen.getByRole('button', { name: 'بازخوانی سبد' }));
    expect(screen.getByTestId('cart-state').textContent).toBe('|0|0');

    mutation.resolve(makeCart('cart-X-after-mutation', 200));
    await waitFor(() => expect(actions.getCart).toHaveBeenCalledTimes(2));
    expect(screen.getByTestId('cart-state').textContent).toBe('|0|0');
    yRead.resolve(cartY);
    await waitFor(() => expect(screen.getByTestId('cart-state').textContent).toBe('cart-Y-product|250|250'));
  });

  it('keeps queued page-flush requests on their stored cart and idempotency key', async () => {
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
    const yRead = deferred<CartSnapshot>();
    queue.listQueuedCartAdds.mockResolvedValueOnce([{
      id: 'saved-operation-key', cartId: 'cart-X', productId: 'product-1', quantity: 2,
      apiBaseUrl: 'https://api.test', addedAt: 1
    }]);
    actions.getCart.mockReturnValueOnce(yRead.promise);
    actions.addItem.mockResolvedValue(emptyCart);
    cartIdentity.getCartId.mockReturnValue('cart-Y');
    render(<CartProvider><CartAddHarness /></CartProvider>);

    window.dispatchEvent(new Event('online'));

    await waitFor(() => expect(actions.addItem).toHaveBeenCalledWith('product-1', 2, 'saved-operation-key', 'cart-X'));
    await waitFor(() => expect(queue.removeQueuedCartAdd).toHaveBeenCalledWith('saved-operation-key'));
    await waitFor(() => expect(actions.getCart).toHaveBeenCalledTimes(1));
    expect(screen.getByTestId('cart-state').textContent).toBe('|0|0');
    yRead.resolve(makeCart('cart-Y-product', 250));
    await waitFor(() => expect(screen.getByTestId('cart-state').textContent).toBe('cart-Y-product|250|250'));
    expect(actions.getCart).toHaveBeenCalledTimes(1);
  });

  it('keeps a permanently rejected queue row and reports it as needing review, not synced', async () => {
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
    queue.listQueuedCartAdds.mockResolvedValueOnce([{
      id: 'rejected-operation', cartId: 'cart-A', productId: 'product-1', quantity: 1,
      apiBaseUrl: 'https://api.test', addedAt: 1
    }]);
    queue.countQueuedCartAdds.mockResolvedValue(1);
    actions.addItem.mockRejectedValue(new ApiError('این افزودن پذیرفته نشد.', 422));
    render(<CartProvider><CartAddHarness /></CartProvider>);

    window.dispatchEvent(new Event('online'));

    await waitFor(() => expect(queue.markQueuedCartAddRejected).toHaveBeenCalledWith('rejected-operation'));
    expect(queue.removeQueuedCartAdd).not.toHaveBeenCalled();
    await waitFor(() => expect(screen.getByTestId('sync-state').textContent).toContain('نیاز به بررسی'));
    expect(screen.getByTestId('sync-state').textContent).toContain('1|');
  });
});
