import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { isApiError, errorMessage } from '../api/errors';
import type { AppliedCoupon, CartSnapshot, Product } from '../api/types';
import { getCart } from '../api/resources/cart/actions/getCart';
import { addItem } from '../api/resources/cart/actions/addItem';
import { setQuantity as setQuantityAction } from '../api/resources/cart/actions/setQuantity';
import { removeItem as removeItemAction } from '../api/resources/cart/actions/removeItem';
import { getCartId } from '../api/cartId';
import { countQueuedCartAdds, enqueueCartAdd, listQueuedCartAdds, markQueuedCartAddRejected, removeQueuedCartAdd, requestCartQueueSync } from '../pwa/cartQueue';

const emptyCart: CartSnapshot = { items: [], subtotal: 0, deliveryFee: 0, discount: 0, total: 0, currency: 'TOM' };

interface CartContextValue {
  cart: CartSnapshot;
  busy: boolean;
  error: string | null;
  itemCount: number;
  loaded: boolean;
  ensureLoaded: () => Promise<void>;
  refresh: () => Promise<void>;
  add: (product: Product, quantity?: number) => Promise<'added' | 'queued' | false>;
  pendingSyncCount: number;
  syncNotice: string | null;
  setQuantity: (lineId: string, quantity: number) => Promise<boolean>;
  remove: (lineId: string) => Promise<boolean>;
  clearAfterSuccessfulPayment: () => Promise<boolean>;
  clearError: () => void;
  /** The coupon the server accepted for this cart, or null. Cleared when the basket changes. */
  coupon: AppliedCoupon | null;
  setCoupon: (coupon: AppliedCoupon | null) => void;
}

const CartContext = createContext<CartContextValue | null>(null);

export function CartProvider({ children }: { children: ReactNode }) {
  const [cart, setCart] = useState<CartSnapshot>(emptyCart);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [loaded, setLoaded] = useState(false);
  const [coupon, setCoupon] = useState<AppliedCoupon | null>(null);
  const [pendingSyncCount, setPendingSyncCount] = useState(0);
  const [syncNotice, setSyncNotice] = useState<string | null>(null);
  const loadedRef = useRef(false);
  const chain = useRef<Promise<unknown>>(Promise.resolve());

  // A coupon belongs to the exact basket it was validated against, so any change to the lines
  // drops it and the customer re-applies the code (D-03, D-10).
  const cartSignature = cart.items.map((line) => `${line.product.id}:${line.quantity}`).join('|');
  useEffect(() => {
    setCoupon(null);
  }, [cartSignature]);

  // Mutations are serialised so two quick clicks cannot overwrite each other's snapshot.
  const enqueue = useCallback(<T,>(operation: () => Promise<T>): Promise<T> => {
    const next = chain.current.then(operation, operation);
    chain.current = next.catch(() => undefined);
    return next;
  }, []);

  const run = useCallback(async (operation: () => Promise<CartSnapshot>, onlyIfNeeded = false): Promise<boolean> => {
    if (onlyIfNeeded && loadedRef.current) return true;
    setBusy(true);
    setError(null);
    try {
      let snapshot: CartSnapshot;
      try {
        snapshot = await operation();
      } catch (failure) {
        if (!isApiError(failure) || !failure.isConflict) throw failure;
        // A stale basket version: re-read the server copy once, then retry the mutation.
        setCart(await getCart());
        snapshot = await operation();
      }
      setCart(snapshot);
      loadedRef.current = true;
      setLoaded(true);
      return true;
    } catch (failure) {
      setError(errorMessage(failure));
      return false;
    } finally {
      setBusy(false);
    }
  }, [loaded]);

  const ensureLoaded = useCallback(async () => {
    await enqueue(() => run(() => getCart(), true));
  }, [enqueue, run]);

  const refresh = useCallback(async () => {
    await enqueue(() => run(() => getCart()));
  }, [enqueue, run]);

  const refreshPendingCount = useCallback(async () => {
    try { setPendingSyncCount(await countQueuedCartAdds()); } catch { /* Offline storage may be unavailable. */ }
  }, []);

  const queueAdd = useCallback(async (productId: string, quantity: number, idempotencyKey: string) => {
    await enqueueCartAdd({ id: idempotencyKey, cartId: getCartId(), productId, quantity });
    await refreshPendingCount();
    setSyncNotice('Ø§ÙØ²ÙˆØ¯Ù† Ø¨Ù‡ Ø³Ø¨Ø¯ Ù¾Ø³ Ø§Ø² Ø§ØªØµØ§Ù„ Ø§Ù†Ø¬Ø§Ù… Ù…ÛŒâ€ŒØ´ÙˆØ¯.');
    const delegated = await requestCartQueueSync();
    if (!delegated && navigator.onLine) {
      try {
        const snapshot = await addItem(productId, quantity, idempotencyKey, getCartId());
        await removeQueuedCartAdd(idempotencyKey);
        setCart(snapshot);
        await refreshPendingCount();
        setSyncNotice(null);
        return 'added' as const;
      } catch (failure) {
        if (isApiError(failure) && failure.status >= 400 && failure.status < 500 && ![408, 409, 429].includes(failure.status)) {
          await markQueuedCartAddRejected(idempotencyKey);
          setSyncNotice('Ø§ÙÙ‡Ø§ÙÙ‡ Ø³Ø¨Ø¯ Ø±Ø¯ Ø´Ø¯ Ùˆ Ù†ÛŒØ§Ø² Ø¨Ù‡ Ø¨Ø±Ø±Ø³ÛŒ Ø¯Ø§Ø±Ø¯.');
        }
      }
    }
    await refreshPendingCount();
    return 'queued' as const;
  }, [refreshPendingCount]);

  useEffect(() => {
    void ensureLoaded();
  }, [ensureLoaded]);

  useEffect(() => { void refreshPendingCount(); }, [refreshPendingCount]);

  const flushPendingAdds = useCallback(async () => {
    const items = await listQueuedCartAdds();
    let rejected = 0;
    for (const item of items) {
      if (item.failure) { rejected++; continue; }
      try {
        await addItem(item.productId, item.quantity, item.id, item.cartId);
        await removeQueuedCartAdd(item.id);
      } catch (failure) {
        if (isApiError(failure) && failure.status >= 400 && failure.status < 500 && ![408, 409, 429].includes(failure.status)) {
          await markQueuedCartAddRejected(item.id);
          rejected++;
          continue;
        }
        break;
      }
    }
    const remaining = await countQueuedCartAdds();
    setPendingSyncCount(remaining);
    setSyncNotice(rejected > 0
      ? 'Ø¨Ø±Ø®ÛŒ Ø§ÙÙ‡Ø§ÙØ§Øª Ø³Ø¨Ø¯ Ù†ÛŒØ§Ø² Ø¨Ù‡ Ø¨Ø±Ø±Ø³ÛŒ Ø¯Ø§Ø±Ù†Ø¯.'
      : remaining === 0 ? 'ØªØºÛŒÛŒØ±Ø§Øª Ø³Ø¨Ø¯ Ø³Ù†Ú¯Ø§Ù… Ø´Ø¯.' : 'Ø§Ù…Ø§Ù‡â€ŒÙ‡Ø§ÛŒ Ø³Ø¨Ø¯ Ù‡Ù†ÙˆØ² Ø¯Ø± ØµÙ Ø§Ù†ØØ§Ø± Ù‡Ø³ØªÙ†Ø¯.');
    if (remaining < items.length) await enqueue(() => run(() => getCart()));
  }, [enqueue, run]);

  useEffect(() => {
    const onOnline = async () => {
      const registered = await requestCartQueueSync();
      if (!registered) await flushPendingAdds();
    };
    const onWorkerMessage = (event: MessageEvent<{ type?: string; remaining?: number; rejected?: number }>) => {
      if (event.data?.type !== 'CART_SYNC_UPDATED') return;
      const remaining = event.data.remaining ?? 0;
      setPendingSyncCount(remaining);
      setSyncNotice(event.data.rejected
        ? 'Ø¨Ø±Ø®ÛŒ Ø§ÙÙ‡Ø§ÙØ§Øª Ø³Ø¨Ø¯ Ù†ÛŒØ§Ø² Ø¨Ù‡ Ø¨Ø±Ø±Ø³ÛŒ Ø¯Ø§Ø±Ù†Ø¯.'
        : remaining === 0 ? null : 'Ø§Ù…Ø§Ù‡â€ŒÙ‡Ø§ÛŒ Ø³Ø¨Ø¯ Ù‡Ù†ÙˆØ² Ø¯Ø± ØµÙ Ø§Ù†ØØ§Ø± Ù‡Ø³ØªÙ†Ø¯.');
      if (remaining === 0) void refresh();
    };
    window.addEventListener('online', onOnline);
    navigator.serviceWorker?.addEventListener('message', onWorkerMessage);
    return () => {
      window.removeEventListener('online', onOnline);
      navigator.serviceWorker?.removeEventListener('message', onWorkerMessage);
    };
  }, [flushPendingAdds, refresh]);

  const add = useCallback((product: Product, quantity?: number): Promise<'added' | 'queued' | false> => {
    const policy = product.quantityPolicy;
    const amount = quantity ?? (policy?.byWeight ? policy.minimumQuantity : 1);
    const operation = async (): Promise<'added' | 'queued' | false> => {
      const idempotencyKey = crypto.randomUUID();
      if (!navigator.onLine) return queueAdd(product.id, amount, idempotencyKey);
      setBusy(true);
      setError(null);
      try {
        const snapshot = await addItem(product.id, amount, idempotencyKey);
        setCart(snapshot);
        loadedRef.current = true;
        setLoaded(true);
        return 'added';
      } catch (failure) {
        if (failure instanceof TypeError) return queueAdd(product.id, amount, idempotencyKey);
        setError(errorMessage(failure));
        return false;
      } finally {
        setBusy(false);
      }
    };
    return enqueue(operation);
  }, [enqueue, queueAdd]);

  const setQuantity = useCallback((lineId: string, quantity: number) => {
    if (quantity < 1) return enqueue(() => run(() => removeItemAction(lineId)));
    return enqueue(() => run(() => setQuantityAction(lineId, quantity)));
  }, [enqueue, run]);

  const remove = useCallback((lineId: string) => enqueue(() => run(() => removeItemAction(lineId))), [enqueue, run]);

  const clearAfterSuccessfulPayment = useCallback(() => enqueue(async () => {
    setBusy(true);
    setError(null);
    let latest: CartSnapshot | null = null;
    try {
      latest = await getCart();
      for (const line of latest.items) latest = await removeItemAction(line.id);
      setCart(latest);
      loadedRef.current = true;
      setLoaded(true);
      return true;
    } catch (failure) {
      if (latest) setCart(latest);
      setError(errorMessage(failure));
      return false;
    } finally {
      setBusy(false);
    }
  }), [enqueue]);

  const itemCount = useMemo(() => cart.items.reduce((total, line) => total + (line.product.quantityPolicy?.byWeight ? 1 : line.quantity), 0), [cart]);

  const value = useMemo<CartContextValue>(() => ({
    cart,
    busy,
    error,
    pendingSyncCount,
    syncNotice,
    itemCount,
    loaded,
    ensureLoaded,
    refresh,
    add,
    setQuantity,
    remove,
    clearAfterSuccessfulPayment,
    clearError: () => setError(null),
    coupon,
    setCoupon
  }), [cart, busy, error, pendingSyncCount, syncNotice, itemCount, loaded, ensureLoaded, refresh, add, setQuantity, remove, clearAfterSuccessfulPayment, coupon]);

  return <CartContext.Provider value={value}>{children}</CartContext.Provider>;
}

export function useCart(): CartContextValue {
  const context = useContext(CartContext);
  if (!context) throw new Error('useCart must be used inside CartProvider.');
  return context;
}
