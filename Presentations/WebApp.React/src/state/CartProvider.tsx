import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { isApiError, errorMessage } from '../api/errors';
import type { AppliedCoupon, CartSnapshot, Product } from '../api/types';
import { getCart } from '../api/resources/cart/actions/getCart';
import { addItem } from '../api/resources/cart/actions/addItem';
import { setQuantity as setQuantityAction } from '../api/resources/cart/actions/setQuantity';
import { removeItem as removeItemAction } from '../api/resources/cart/actions/removeItem';

const emptyCart: CartSnapshot = { items: [], subtotal: 0, deliveryFee: 0, discount: 0, total: 0, currency: 'TOM' };

interface CartContextValue {
  cart: CartSnapshot;
  busy: boolean;
  error: string | null;
  itemCount: number;
  loaded: boolean;
  ensureLoaded: () => Promise<void>;
  refresh: () => Promise<void>;
  add: (product: Product, quantity?: number) => Promise<boolean>;
  setQuantity: (lineId: string, quantity: number) => Promise<boolean>;
  remove: (lineId: string) => Promise<boolean>;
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

  useEffect(() => {
    void ensureLoaded();
  }, [ensureLoaded]);

  const add = useCallback((product: Product, quantity?: number) => {
    const policy = product.quantityPolicy;
    const amount = quantity ?? (policy?.byWeight ? policy.minimumQuantity : 1);
    return enqueue(() => run(() => addItem(product.id, amount)));
  }, [enqueue, run]);

  const setQuantity = useCallback((lineId: string, quantity: number) => {
    if (quantity < 1) return enqueue(() => run(() => removeItemAction(lineId)));
    return enqueue(() => run(() => setQuantityAction(lineId, quantity)));
  }, [enqueue, run]);

  const remove = useCallback((lineId: string) => enqueue(() => run(() => removeItemAction(lineId))), [enqueue, run]);

  const itemCount = useMemo(() => cart.items.reduce((total, line) => total + (line.product.quantityPolicy?.byWeight ? 1 : line.quantity), 0), [cart]);

  const value = useMemo<CartContextValue>(() => ({
    cart,
    busy,
    error,
    itemCount,
    loaded,
    ensureLoaded,
    refresh,
    add,
    setQuantity,
    remove,
    clearError: () => setError(null),
    coupon,
    setCoupon
  }), [cart, busy, error, itemCount, loaded, ensureLoaded, refresh, add, setQuantity, remove, coupon]);

  return <CartContext.Provider value={value}>{children}</CartContext.Provider>;
}

export function useCart(): CartContextValue {
  const context = useContext(CartContext);
  if (!context) throw new Error('useCart must be used inside CartProvider.');
  return context;
}
