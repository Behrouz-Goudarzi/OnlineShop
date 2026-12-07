import 'fake-indexeddb/auto';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError } from '../api/errors';
import type { CartLine, CartSnapshot, Product } from '../api/types';

const actions = vi.hoisted(() => ({ getCart: vi.fn(), addItem: vi.fn(), setQuantity: vi.fn(), removeItem: vi.fn() }));
const cartIdentity = vi.hoisted(() => ({ getCartId: vi.fn() }));
const authState = vi.hoisted(() => ({
  status: 'anonymous' as 'loading' | 'anonymous' | 'authenticated',
  user: null as { id: string } | null
}));
const queue = vi.hoisted(() => ({
  countQueuedCartAdds: vi.fn(), enqueueCartAdd: vi.fn(), listQueuedCartAdds: vi.fn(),
  markQueuedCartAddRejected: vi.fn(), removeQueuedCartAdd: vi.fn(), requestCartQueueSync: vi.fn()
}));

vi.mock('../auth/AuthProvider', () => ({ useAuth: () => authState }));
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

function CartQuotaHarness() {
  const cart = useCart();
  return <>
    {cart.error ? <p role="alert">{cart.error}</p> : null}
    <output data-testid="quota-sync-notice">{cart.syncNotice ?? ''}</output>
    <button onClick={() => void cart.add(product).then(
      (result) => document.body.setAttribute('data-quota-add-result', String(result)),
      (failure: unknown) => document.body.setAttribute('data-quota-add-error', failure instanceof Error ? failure.name : String(failure))
    )}>Attempt offline add</button>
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

async function deleteCartQueueDatabase(name: string): Promise<void> {
  await new Promise<void>((resolve, reject) => {
    const request = indexedDB.deleteDatabase(name);
    request.onsuccess = () => resolve();
    request.onerror = () => reject(request.error);
    request.onblocked = () => reject(new Error('Cart queue database is still open.'));
  });
}

async function putRawAccountCartQueueRow(row: Record<string, unknown>): Promise<void> {
  const database = await new Promise<IDBDatabase>((resolve, reject) => {
    const request = indexedDB.open('onlineshop-account-cart-data', 1);
    request.onupgradeneeded = () => request.result.createObjectStore('pending-account-cart-adds', { keyPath: 'id' });
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
  try {
    const transaction = database.transaction('pending-account-cart-adds', 'readwrite');
    transaction.objectStore('pending-account-cart-adds').put(row);
    await new Promise<void>((resolve, reject) => {
      transaction.oncomplete = () => resolve();
      transaction.onerror = () => reject(transaction.error);
      transaction.onabort = () => reject(transaction.error);
    });
  } finally {
    database.close();
  }
}

async function readRawAccountCartQueueRow(id: string): Promise<Record<string, unknown> | undefined> {
  const database = await new Promise<IDBDatabase>((resolve, reject) => {
    const request = indexedDB.open('onlineshop-account-cart-data', 1);
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
  try {
    return await new Promise<Record<string, unknown> | undefined>((resolve, reject) => {
      const request = database.transaction('pending-account-cart-adds', 'readonly').objectStore('pending-account-cart-adds').get(id);
      request.onsuccess = () => resolve(request.result as Record<string, unknown> | undefined);
      request.onerror = () => reject(request.error);
    });
  } finally {
    database.close();
  }
}

async function connectQueueMocksToStorage() {
  const realQueue = await vi.importActual<typeof import('../pwa/cartQueue')>('../pwa/cartQueue');
  queue.countQueuedCartAdds.mockImplementation((...args) => realQueue.countQueuedCartAdds(...args));
  queue.enqueueCartAdd.mockImplementation((item) => realQueue.enqueueCartAdd(item));
  queue.listQueuedCartAdds.mockImplementation(() => realQueue.listQueuedCartAdds());
  queue.markQueuedCartAddRejected.mockImplementation((id) => realQueue.markQueuedCartAddRejected(id));
  queue.removeQueuedCartAdd.mockImplementation((id) => realQueue.removeQueuedCartAdd(id));
  return realQueue;
}

describe('CartProvider offline additions', () => {
  beforeEach(() => {
    authState.status = 'anonymous';
    authState.user = null;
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
    document.body.removeAttribute('data-quota-add-result');
    document.body.removeAttribute('data-quota-add-error');
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
  });

  it('queues the client operation key and reports that the addition is pending', async () => {
    queue.countQueuedCartAdds.mockResolvedValue(1);
    render(<CartProvider><CartAddHarness /></CartProvider>);
    fireEvent.click(screen.getByRole('button', { name: 'افزودن' }));

    await waitFor(() => expect(document.body.getAttribute('data-add-result')).toBe('queued'));
    expect(queue.enqueueCartAdd).toHaveBeenCalledWith(expect.objectContaining({
      id: expect.any(String), productId: 'product-1', quantity: 1, owner: { kind: 'guest' }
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
      id: expect.any(String), cartId: 'cart-A', productId: 'product-1', quantity: 1, owner: { kind: 'guest' }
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
      id: firstCall?.[2], cartId: 'cart-A', productId: 'product-1', quantity: 1, owner: { kind: 'guest' }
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
    await waitFor(() => expect(queue.countQueuedCartAdds).toHaveBeenCalledWith('cart-Y', { kind: 'guest' }));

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

  it('does not send account A work when account B is current', async () => {
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
    authState.status = 'authenticated';
    authState.user = { id: 'account-B' };
    queue.listQueuedCartAdds.mockResolvedValueOnce([
      { id: 'operation-A', cartId: 'shared-cart', productId: 'product-A', quantity: 1, owner: { kind: 'account', userId: 'account-A' }, apiBaseUrl: 'https://api.test', addedAt: 1 },
      { id: 'operation-B', cartId: 'shared-cart', productId: 'product-B', quantity: 1, owner: { kind: 'account', userId: 'account-B' }, apiBaseUrl: 'https://api.test', addedAt: 2 }
    ]);
    actions.addItem.mockResolvedValue(emptyCart);
    render(<CartProvider><CartAddHarness /></CartProvider>);

    window.dispatchEvent(new Event('online'));

    await waitFor(() => expect(actions.addItem).toHaveBeenCalledWith('product-B', 1, 'operation-B', 'shared-cart'));
    expect(actions.addItem).not.toHaveBeenCalledWith('product-A', 1, 'operation-A', 'shared-cart');
  });

  it('keeps legacy queue rows without an owner out of page transport', async () => {
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
    authState.status = 'authenticated';
    authState.user = { id: 'account-A' };
    queue.listQueuedCartAdds.mockResolvedValueOnce([
      { id: 'legacy-operation', cartId: 'shared-cart', productId: 'legacy-product', quantity: 1, apiBaseUrl: 'https://api.test', addedAt: 1 }
    ]);
    actions.addItem.mockResolvedValue(emptyCart);
    render(<CartProvider><CartAddHarness /></CartProvider>);

    window.dispatchEvent(new Event('online'));

    await waitFor(() => expect(queue.listQueuedCartAdds).toHaveBeenCalled());
    expect(actions.addItem).not.toHaveBeenCalled();
    expect(queue.removeQueuedCartAdd).not.toHaveBeenCalledWith('legacy-operation');
  });

  it('replays actual queued adds only for their authenticated owner', async () => {
    const actualQueue = await connectQueueMocksToStorage();
    const databaseNames = ['onlineshop-private-browser-data', 'onlineshop-account-cart-data'];
    await Promise.all(databaseNames.map(deleteCartQueueDatabase));
    try {
      const randomUUID = vi.spyOn(crypto, 'randomUUID')
        .mockReturnValueOnce('00000000-0000-4000-8000-00000000000a')
        .mockReturnValueOnce('00000000-0000-4000-8000-00000000000b');
      Object.defineProperty(navigator, 'onLine', { configurable: true, value: false });
      cartIdentity.getCartId.mockReturnValue('shared-cart');
      authState.status = 'authenticated';
      authState.user = { id: 'account-A' };
      actions.addItem.mockResolvedValue(emptyCart);
      const view = render(<CartProvider><CartAddHarness /></CartProvider>);
      await waitFor(() => expect(actions.getCart).toHaveBeenCalled());

      fireEvent.click(screen.getAllByRole('button')[0]!);
      await waitFor(async () => expect((await actualQueue.listQueuedCartAdds()).filter((item) => item.owner?.kind === 'account').length).toBe(1));
      const operationA = (await actualQueue.listQueuedCartAdds()).find((item) => item.owner?.kind === 'account' && item.owner.userId === 'account-A');
      if (!operationA) throw new Error('Account A operation was not enqueued');

      authState.user = { id: 'account-B' };
      view.rerender(<CartProvider><CartAddHarness /></CartProvider>);
      document.body.removeAttribute('data-add-result');
      fireEvent.click(screen.getAllByRole('button')[0]!);
      await waitFor(async () => expect((await actualQueue.listQueuedCartAdds()).filter((item) => item.owner?.kind === 'account').length).toBe(2));
      await waitFor(() => expect(document.body.getAttribute('data-add-result')).toBe('queued'));
      const operationB = (await actualQueue.listQueuedCartAdds()).find((item) => item.owner?.kind === 'account' && item.owner.userId === 'account-B');
      if (!operationB) throw new Error('Account B operation was not enqueued');

      Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
      window.dispatchEvent(new Event('online'));
      await waitFor(() => expect(actions.addItem).toHaveBeenCalledWith('product-1', 1, operationB.id, 'shared-cart'));
      await waitFor(async () => expect((await actualQueue.listQueuedCartAdds()).map((item) => item.id)).toEqual([operationA.id]));
      await waitFor(() => expect(actions.getCart).toHaveBeenCalledTimes(2));
      expect(actions.addItem.mock.calls.map((call) => call[2])).toEqual([operationB.id]);

      authState.user = { id: 'account-A' };
      view.rerender(<CartProvider><CartAddHarness /></CartProvider>);
      window.dispatchEvent(new Event('online'));
      await waitFor(() => expect(actions.addItem.mock.calls.map((call) => call[2])).toEqual([operationB.id, operationA.id]));
      await waitFor(async () => expect(await actualQueue.listQueuedCartAdds()).toHaveLength(0));
      randomUUID.mockRestore();
    } finally {
      vi.restoreAllMocks();
      await Promise.all(databaseNames.map(deleteCartQueueDatabase));
    }
  });

  it('reuses the original HTTP idempotency key when replaying an add after a network failure', async () => {
    const actualQueue = await connectQueueMocksToStorage();
    const databaseNames = ['onlineshop-private-browser-data', 'onlineshop-account-cart-data'];
    await Promise.all(databaseNames.map(deleteCartQueueDatabase));
    const requests: Array<{ input: RequestInfo | URL; init?: RequestInit }> = [];
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      requests.push({ input, init });
      if (requests.length === 1) {
        Object.defineProperty(navigator, 'onLine', { configurable: true, value: false });
        throw new TypeError('Network connection was lost.');
      }
      return new Response(JSON.stringify(emptyCart), { status: 200, headers: { 'Content-Type': 'application/json' } });
    });

    try {
      const actualAddItem = await vi.importActual<typeof import('../api/resources/cart/actions/addItem')>('../api/resources/cart/actions/addItem');
      vi.stubGlobal('fetch', fetchMock);
      actions.addItem.mockImplementation(actualAddItem.addItem);
      Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
      cartIdentity.getCartId.mockReturnValue('stable-cart');
      render(<CartProvider><CartAddHarness /></CartProvider>);

      fireEvent.click(screen.getAllByRole('button')[0]!);
      await waitFor(() => expect(document.body.getAttribute('data-add-result')).toBe('queued'));
      expect(requests).toHaveLength(1);
      expect(await actualQueue.listQueuedCartAdds()).toHaveLength(1);

      Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
      window.dispatchEvent(new Event('online'));
      await waitFor(() => expect(requests).toHaveLength(2));
      await waitFor(async () => expect(await actualQueue.listQueuedCartAdds()).toHaveLength(0));

      const firstRequest = requests[0]!;
      const replayRequest = requests[1]!;
      const firstKey = new Headers(firstRequest.init?.headers).get('Idempotency-Key');
      const replayKey = new Headers(replayRequest.init?.headers).get('Idempotency-Key');
      expect(firstKey).toBeTruthy();
      expect(replayKey).toBe(firstKey);
      expect(new URL(String(firstRequest.input)).pathname).toBe('/api/cart/items');
      expect(new URL(String(replayRequest.input)).pathname).toBe('/api/cart/items');
      expect(JSON.parse(String(firstRequest.init?.body))).toEqual({ productId: 'product-1', quantity: 1 });
      expect(JSON.parse(String(replayRequest.init?.body))).toEqual({ productId: 'product-1', quantity: 1 });

      const replayReadCount = queue.listQueuedCartAdds.mock.calls.length;
      window.dispatchEvent(new Event('online'));
      await waitFor(() => expect(queue.listQueuedCartAdds).toHaveBeenCalledTimes(replayReadCount + 1));
      expect(requests).toHaveLength(2);
    } finally {
      vi.unstubAllGlobals();
      await Promise.all(databaseNames.map(deleteCartQueueDatabase));
    }
  });

  it('skips a malformed queued row and continues replaying the next valid add', async () => {
    const actualQueue = await connectQueueMocksToStorage();
    const databaseNames = ['onlineshop-private-browser-data', 'onlineshop-account-cart-data'];
    await Promise.all(databaseNames.map(deleteCartQueueDatabase));
    const requests: Array<{ input: RequestInfo | URL; init?: RequestInit }> = [];
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      requests.push({ input, init });
      return new Response(JSON.stringify(emptyCart), { status: 200, headers: { 'Content-Type': 'application/json' } });
    });

    try {
      const actualAddItem = await vi.importActual<typeof import('../api/resources/cart/actions/addItem')>('../api/resources/cart/actions/addItem');
      vi.stubGlobal('fetch', fetchMock);
      actions.addItem.mockImplementation(actualAddItem.addItem);
      Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
      cartIdentity.getCartId.mockReturnValue('active-cart');
      authState.status = 'authenticated';
      authState.user = { id: 'account-A' };
      await actualQueue.enqueueCartAdd({
        id: 'healthy-operation', cartId: 'active-cart', productId: 'product-healthy', quantity: 2,
        owner: { kind: 'account', userId: 'account-A' }
      });
      await putRawAccountCartQueueRow({
        id: 'malformed-operation', cartId: 'active-cart', quantity: 1, apiBaseUrl: 'https://api.test',
        addedAt: 1, owner: { kind: 'account', userId: 'account-A' }
      });
      render(<CartProvider><CartAddHarness /></CartProvider>);
      await waitFor(() => expect(actions.getCart).toHaveBeenCalled());

      window.dispatchEvent(new Event('online'));

      await waitFor(() => expect(requests).toHaveLength(1));
      const request = requests[0]!;
      expect(new Headers(request.init?.headers).get('Idempotency-Key')).toBe('healthy-operation');
      expect(JSON.parse(String(request.init?.body))).toEqual({ productId: 'product-healthy', quantity: 2 });
      await waitFor(async () => expect(await actualQueue.listQueuedCartAdds()).toEqual([
        expect.objectContaining({ id: 'malformed-operation', failure: 'invalid' })
      ]));
      const rawMalformedRow = await readRawAccountCartQueueRow('malformed-operation');
      expect(rawMalformedRow).toEqual(expect.objectContaining({
        id: 'malformed-operation', cartId: 'active-cart', quantity: 1
      }));
      expect(rawMalformedRow).not.toHaveProperty('failure');
      expect(requests.map(({ init }) => new Headers(init?.headers).get('Idempotency-Key'))).toEqual(['healthy-operation']);
    } finally {
      vi.unstubAllGlobals();
      await Promise.all(databaseNames.map(deleteCartQueueDatabase));
    }
  });

  it('shows a clear unsaved message when the offline queue exceeds its storage quota', async () => {
    const actualQueue = await connectQueueMocksToStorage();
    const databaseNames = ['onlineshop-private-browser-data', 'onlineshop-account-cart-data'];
    await Promise.all(databaseNames.map(deleteCartQueueDatabase));
    const generatedKeys: string[] = [];
    const originalRandomUUID = crypto.randomUUID.bind(crypto);

    try {
      await actualQueue.enqueueCartAdd({
        id: 'existing-healthy', cartId: 'cart-A', productId: 'existing-product', quantity: 3,
        owner: { kind: 'account', userId: 'account-A' }
      });
      authState.status = 'authenticated';
      authState.user = { id: 'account-A' };
      vi.spyOn(crypto, 'randomUUID').mockImplementation(() => {
        const key = originalRandomUUID();
        generatedKeys.push(key);
        return key;
      });
      vi.spyOn(IDBObjectStore.prototype, 'put').mockImplementationOnce(() => {
        throw new DOMException('Storage quota exceeded.', 'QuotaExceededError');
      });
      render(<CartProvider><CartQuotaHarness /></CartProvider>);
      await waitFor(() => expect(actions.getCart).toHaveBeenCalled());

      fireEvent.click(screen.getByRole('button', { name: 'Attempt offline add' }));

      await waitFor(() => expect(screen.getByRole('alert').textContent).toBe('فضای ذخیره‌سازی کافی نیست؛ این کالا برای ارسال بعدی ذخیره نشد.'));
      expect(generatedKeys).toHaveLength(1);
      expect(document.body.getAttribute('data-quota-add-result')).toBe('false');
      expect(document.body.getAttribute('data-quota-add-error')).toBeNull();
      expect(screen.getByTestId('quota-sync-notice').textContent).toBe('');
      expect(await readRawAccountCartQueueRow(generatedKeys[0]!)).toBeUndefined();
      expect(await readRawAccountCartQueueRow('existing-healthy')).toEqual(expect.objectContaining({
        id: 'existing-healthy', productId: 'existing-product', quantity: 3
      }));
      expect(actions.addItem).not.toHaveBeenCalled();
    } finally {
      vi.restoreAllMocks();
      await Promise.all(databaseNames.map(deleteCartQueueDatabase));
    }
  });

  it('stops sending account A rows when the account changes during page replay', async () => {
    const actualQueue = await connectQueueMocksToStorage();
    const databaseNames = ['onlineshop-private-browser-data', 'onlineshop-account-cart-data'];
    await Promise.all(databaseNames.map(deleteCartQueueDatabase));
    try {
      const now = vi.spyOn(Date, 'now').mockReturnValue(1);
      await actualQueue.enqueueCartAdd({ id: 'operation-A1', cartId: 'shared-cart', productId: 'product-A1', quantity: 1, owner: { kind: 'account', userId: 'account-A' } });
      await actualQueue.enqueueCartAdd({ id: 'operation-A2', cartId: 'shared-cart', productId: 'product-A2', quantity: 1, owner: { kind: 'account', userId: 'account-A' } });
      await actualQueue.enqueueCartAdd({ id: 'operation-B1', cartId: 'shared-cart', productId: 'product-B1', quantity: 1, owner: { kind: 'account', userId: 'account-B' } });
      now.mockRestore();

      authState.status = 'authenticated';
      authState.user = { id: 'account-A' };
      Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
      const firstARequest = deferred<CartSnapshot>();
      actions.addItem.mockImplementation((_productId, _quantity, idempotencyKey) =>
        idempotencyKey === 'operation-A1' ? firstARequest.promise : Promise.resolve(emptyCart));
      const view = render(<CartProvider><CartAddHarness /></CartProvider>);
      await waitFor(() => expect(actions.getCart).toHaveBeenCalled());
      window.dispatchEvent(new Event('online'));
      await waitFor(() => expect(actions.addItem).toHaveBeenCalledWith('product-A1', 1, 'operation-A1', 'shared-cart'));

      authState.user = { id: 'account-B' };
      view.rerender(<CartProvider><CartAddHarness /></CartProvider>);
      firstARequest.resolve(emptyCart);
      await waitFor(() => expect(actions.addItem).toHaveBeenCalledWith('product-B1', 1, 'operation-B1', 'shared-cart'));
      expect(actions.addItem).not.toHaveBeenCalledWith('product-A2', 1, 'operation-A2', 'shared-cart');
      await waitFor(async () => expect((await actualQueue.listQueuedCartAdds()).map((item) => item.id)).toEqual(['operation-A2']));

      authState.user = { id: 'account-A' };
      view.rerender(<CartProvider><CartAddHarness /></CartProvider>);
      window.dispatchEvent(new Event('online'));
      await waitFor(() => expect(actions.addItem).toHaveBeenCalledWith('product-A2', 1, 'operation-A2', 'shared-cart'));
      await waitFor(async () => expect(await actualQueue.listQueuedCartAdds()).toHaveLength(0));
    } finally {
      await Promise.all(databaseNames.map(deleteCartQueueDatabase));
    }
  });

  it('keeps queued page-flush requests on their stored cart and idempotency key', async () => {
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
    const yRead = deferred<CartSnapshot>();
    queue.listQueuedCartAdds.mockResolvedValueOnce([{
      id: 'saved-operation-key', cartId: 'cart-X', productId: 'product-1', quantity: 2, owner: { kind: 'guest' },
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
      id: 'rejected-operation', cartId: 'cart-A', productId: 'product-1', quantity: 1, owner: { kind: 'guest' },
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
