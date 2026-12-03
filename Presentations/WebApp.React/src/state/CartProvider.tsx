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
  refreshAfterSuccessfulPayment: () => Promise<boolean>;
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
  const activeCartIdRef = useRef(getCartId());
  const loadedCartIdRef = useRef<string | null>(null);
  const busyCartIdRef = useRef<string | null>(null);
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

  const isCurrentCart = useCallback((cartId: string) =>
    activeCartIdRef.current === cartId && getCartId() === cartId, []);

  const activateCart = useCallback((cartId: string) => {
    if (activeCartIdRef.current === cartId) return;
    activeCartIdRef.current = cartId;
    loadedCartIdRef.current = null;
    busyCartIdRef.current = null;
    setCart(emptyCart);
    setCoupon(null);
    setBusy(false);
    setError(null);
    setLoaded(false);
    setSyncNotice(null);
    setPendingSyncCount(0);
    void countQueuedCartAdds(cartId).then((count) => {
      if (activeCartIdRef.current === cartId && getCartId() === cartId) setPendingSyncCount(count);
    }).catch(() => { /* Offline storage may be unavailable. */ });
  }, []);

  const run = useCallback(async (cartId: string, operation: (cartId: string) => Promise<CartSnapshot>, onlyIfNeeded = false): Promise<boolean> => {
    if (onlyIfNeeded && loadedCartIdRef.current === cartId) return true;
    if (isCurrentCart(cartId)) {
      busyCartIdRef.current = cartId;
      setBusy(true);
      setError(null);
    }
    try {
      let snapshot: CartSnapshot;
      try {
        snapshot = await operation(cartId);
      } catch (failure) {
        if (!isApiError(failure) || !failure.isConflict) throw failure;
        // A stale basket version: re-read the server copy once, then retry the mutation.
        const latest = await getCart(undefined, cartId);
        if (isCurrentCart(cartId)) {
          setCart(latest);
          loadedCartIdRef.current = cartId;
          setLoaded(true);
        }
        snapshot = await operation(cartId);
      }
      if (isCurrentCart(cartId)) {
        setCart(snapshot);
        loadedCartIdRef.current = cartId;
        setLoaded(true);
      }
      return true;
    } catch (failure) {
      if (isCurrentCart(cartId)) setError(errorMessage(failure));
      return false;
    } finally {
      if (busyCartIdRef.current === cartId && isCurrentCart(cartId)) {
        busyCartIdRef.current = null;
        setBusy(false);
      }
    }
  }, [isCurrentCart]);

  const ensureLoaded = useCallback(async () => {
    const cartId = getCartId();
    activateCart(cartId);
    await enqueue(() => run(cartId, (targetCartId) => getCart(undefined, targetCartId), true));
  }, [activateCart, enqueue, run]);

  const refresh = useCallback(async () => {
    const cartId = getCartId();
    activateCart(cartId);
    await enqueue(() => run(cartId, (targetCartId) => getCart(undefined, targetCartId)));
  }, [activateCart, enqueue, run]);

  const refreshPendingCount = useCallback(async (cartId: string) => {
    try {
      const count = await countQueuedCartAdds(cartId);
      if (isCurrentCart(cartId)) setPendingSyncCount(count);
    } catch { /* Offline storage may be unavailable. */ }
  }, [isCurrentCart]);

  const queueAdd = useCallback(async (productId: string, quantity: number, idempotencyKey: string, cartId: string) => {
    await enqueueCartAdd({ id: idempotencyKey, cartId, productId, quantity });
    await refreshPendingCount(cartId);
    if (isCurrentCart(cartId)) setSyncNotice('افزودن به سبد پس از اتصال انجام می‌شود.');
    const delegated = await requestCartQueueSync();
    if (!delegated && navigator.onLine) {
      try {
        const snapshot = await addItem(productId, quantity, idempotencyKey, cartId);
        await removeQueuedCartAdd(idempotencyKey);
        if (isCurrentCart(cartId)) {
          setCart(snapshot);
          loadedCartIdRef.current = cartId;
          setLoaded(true);
        }
        await refreshPendingCount(cartId);
        if (isCurrentCart(cartId)) setSyncNotice(null);
        return 'added' as const;
      } catch (failure) {
        if (isApiError(failure) && failure.status >= 400 && failure.status < 500 && ![408, 409, 429].includes(failure.status)) {
          await markQueuedCartAddRejected(idempotencyKey);
          if (isCurrentCart(cartId)) setSyncNotice('افزودن به سبد رد شد و نیاز به بررسی دارد.');
        }
      }
    }
    await refreshPendingCount(cartId);
    return 'queued' as const;
  }, [isCurrentCart, refreshPendingCount]);

  useEffect(() => {
    void ensureLoaded();
  }, [ensureLoaded]);

  useEffect(() => { void refreshPendingCount(getCartId()); }, [refreshPendingCount]);

  const flushPendingAdds = useCallback(async () => {
    const items = await listQueuedCartAdds();
    const syncedCartIds = new Set<string>();
    const rejectedCartIds = new Set<string>();
    for (const item of items) {
      if (item.failure) { rejectedCartIds.add(item.cartId); continue; }
      try {
        await addItem(item.productId, item.quantity, item.id, item.cartId);
        await removeQueuedCartAdd(item.id);
        syncedCartIds.add(item.cartId);
      } catch (failure) {
        if (isApiError(failure) && failure.status >= 400 && failure.status < 500 && ![408, 409, 429].includes(failure.status)) {
          await markQueuedCartAddRejected(item.id);
          rejectedCartIds.add(item.cartId);
          continue;
        }
        break;
      }
    }
    const activeCartId = getCartId();
    activateCart(activeCartId);
    const remaining = await countQueuedCartAdds(activeCartId);
    if (isCurrentCart(activeCartId)) setPendingSyncCount(remaining);
    if (rejectedCartIds.has(activeCartId)) setSyncNotice('برخی افزوده‌های سبد نیاز به بررسی دارند.');
    else if (syncedCartIds.has(activeCartId)) {
      setSyncNotice(remaining === 0 ? 'تغییرات سبد همگام شد.' : 'افزوده‌های این سبد همگام شد؛ موارد دیگری در انتظارند.');
    }
    if (syncedCartIds.has(activeCartId)) await enqueue(() => run(activeCartId, (targetCartId) => getCart(undefined, targetCartId)));
  }, [activateCart, enqueue, isCurrentCart, run]);

  useEffect(() => {
    const onOnline = async () => {
      const registered = await requestCartQueueSync();
      if (!registered) await flushPendingAdds();
    };
    const onWorkerMessage = (event: MessageEvent<{ type?: string; remaining?: number; rejected?: number; syncedCartIds?: string[]; rejectedCartIds?: string[] }>) => {
      if (event.data?.type !== 'CART_SYNC_UPDATED') return;
      const remaining = event.data.remaining ?? 0;
      const syncedCartIds = event.data.syncedCartIds ?? [];
      const rejectedCartIds = event.data.rejectedCartIds ?? [];
      const activeCartId = getCartId();
      activateCart(activeCartId);
      void countQueuedCartAdds(activeCartId).then((activeRemaining) => {
        if (!isCurrentCart(activeCartId)) return;
        setPendingSyncCount(activeRemaining);
        if (rejectedCartIds.includes(activeCartId)) setSyncNotice('برخی افزوده‌های سبد نیاز به بررسی دارند.');
        else if (syncedCartIds.includes(activeCartId)) setSyncNotice(activeRemaining === 0 ? 'تغییرات سبد همگام شد.' : 'افزوده‌های این سبد همگام شد؛ موارد دیگری در انتظارند.');
      }).catch(() => { /* Keep the current count if offline storage is unavailable. */ });
      if (syncedCartIds.includes(activeCartId) || (syncedCartIds.length === 0 && remaining === 0)) void refresh();
    };
    window.addEventListener('online', onOnline);
    navigator.serviceWorker?.addEventListener('message', onWorkerMessage);
    return () => {
      window.removeEventListener('online', onOnline);
      navigator.serviceWorker?.removeEventListener('message', onWorkerMessage);
    };
  }, [activateCart, flushPendingAdds, isCurrentCart, refresh]);

  const add = useCallback((product: Product, quantity?: number): Promise<'added' | 'queued' | false> => {
    const policy = product.quantityPolicy;
    const amount = quantity ?? (policy?.byWeight ? policy.minimumQuantity : 1);
    const cartId = getCartId();
    activateCart(cartId);
    const idempotencyKey = crypto.randomUUID();
    const operation = async (): Promise<'added' | 'queued' | false> => {
      if (!navigator.onLine) return queueAdd(product.id, amount, idempotencyKey, cartId);
      if (isCurrentCart(cartId)) {
        busyCartIdRef.current = cartId;
        setBusy(true);
        setError(null);
      }
      try {
        const snapshot = await addItem(product.id, amount, idempotencyKey, cartId);
        if (isCurrentCart(cartId)) {
          setCart(snapshot);
          loadedCartIdRef.current = cartId;
          setLoaded(true);
        }
        return 'added';
      } catch (failure) {
        if (failure instanceof TypeError) return queueAdd(product.id, amount, idempotencyKey, cartId);
        if (isCurrentCart(cartId)) setError(errorMessage(failure));
        return false;
      } finally {
        if (busyCartIdRef.current === cartId && isCurrentCart(cartId)) {
          busyCartIdRef.current = null;
          setBusy(false);
        }
      }
    };
    return enqueue(operation);
  }, [activateCart, enqueue, isCurrentCart, queueAdd]);

  const setQuantity = useCallback((lineId: string, quantity: number) => {
    const cartId = getCartId();
    activateCart(cartId);
    if (quantity < 1) return enqueue(() => run(cartId, (targetCartId) => removeItemAction(lineId, targetCartId)));
    return enqueue(() => run(cartId, (targetCartId) => setQuantityAction(lineId, quantity, targetCartId)));
  }, [activateCart, enqueue, run]);

  const remove = useCallback((lineId: string) => {
    const cartId = getCartId();
    activateCart(cartId);
    return enqueue(() => run(cartId, (targetCartId) => removeItemAction(lineId, targetCartId)));
  }, [activateCart, enqueue, run]);

  const refreshAfterSuccessfulPayment = useCallback(() => {
    const cartId = getCartId();
    activateCart(cartId);
    return enqueue(async () => {
      if (!isCurrentCart(cartId)) return false;
      busyCartIdRef.current = cartId;
      setBusy(true);
      setError(null);
      let latest: CartSnapshot | null = null;
      try {
        latest = await getCart(undefined, cartId);
        if (isCurrentCart(cartId)) {
          setCart(latest);
          loadedCartIdRef.current = cartId;
          setLoaded(true);
        }
        return true;
      } catch (failure) {
        if (latest && isCurrentCart(cartId)) setCart(latest);
        if (isCurrentCart(cartId)) setError(errorMessage(failure));
        return false;
      } finally {
        if (busyCartIdRef.current === cartId && isCurrentCart(cartId)) {
          busyCartIdRef.current = null;
          setBusy(false);
        }
      }
    });
  }, [activateCart, enqueue, isCurrentCart]);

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
    refreshAfterSuccessfulPayment,
    clearError: () => setError(null),
    coupon,
    setCoupon
  }), [cart, busy, error, pendingSyncCount, syncNotice, itemCount, loaded, ensureLoaded, refresh, add, setQuantity, remove, refreshAfterSuccessfulPayment, coupon]);

  return <CartContext.Provider value={value}>{children}</CartContext.Provider>;
}

export function useCart(): CartContextValue {
  const context = useContext(CartContext);
  if (!context) throw new Error('useCart must be used inside CartProvider.');
  return context;
}
