import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { errorMessage } from '../api/errors';
import { useAuth } from '../auth/AuthProvider';
import { listWishlist } from '../api/resources/wishlist/actions/listWishlist';
import { addToWishlist } from '../api/resources/wishlist/actions/addToWishlist';
import { removeFromWishlist } from '../api/resources/wishlist/actions/removeFromWishlist';

interface WishlistContextValue {
  ids: ReadonlySet<string>;
  products: Awaited<ReturnType<typeof listWishlist>>;
  loading: boolean;
  error: string | null;
  has: (productId: string) => boolean;
  toggle: (productId: string) => Promise<void>;
  reload: () => Promise<void>;
}

const WishlistContext = createContext<WishlistContextValue | null>(null);

export function WishlistProvider({ children }: { children: ReactNode }) {
  const { isAuthenticated, status } = useAuth();
  const [ids, setIds] = useState<ReadonlySet<string>>(new Set());
  const [products, setProducts] = useState<WishlistContextValue['products']>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const reload = useCallback(async () => {
    if (!isAuthenticated) {
      setIds(new Set());
      setProducts([]);
      return;
    }
    setLoading(true);
    setError(null);
    try {
      const items = await listWishlist();
      setProducts(items);
      setIds(new Set(items.map((item) => item.id)));
    } catch (failure) {
      setError(errorMessage(failure));
    } finally {
      setLoading(false);
    }
  }, [isAuthenticated]);

  useEffect(() => {
    if (status !== 'loading') void reload();
  }, [status, reload]);

  const toggle = useCallback(async (productId: string) => {
    if (!isAuthenticated) throw new Error('برای ذخیرهٔ محصول ابتدا وارد حساب خود شوید.');
    const saved = ids.has(productId);
    // Optimistic flip with rollback: the heart reacts immediately and reverts on failure.
    setIds((current) => {
      const next = new Set(current);
      if (saved) next.delete(productId);
      else next.add(productId);
      return next;
    });
    try {
      const nextIds = saved ? await removeFromWishlist(productId) : await addToWishlist(productId);
      setIds(new Set(nextIds));
      setProducts((current) => saved ? current.filter((item) => item.id !== productId) : current);
    } catch (failure) {
      setIds(new Set(ids));
      setError(errorMessage(failure));
      throw failure;
    }
  }, [ids, isAuthenticated]);

  const value = useMemo<WishlistContextValue>(() => ({
    ids,
    products,
    loading,
    error,
    has: (productId) => ids.has(productId),
    toggle,
    reload
  }), [ids, products, loading, error, toggle, reload]);

  return <WishlistContext.Provider value={value}>{children}</WishlistContext.Provider>;
}

export function useWishlist(): WishlistContextValue {
  const context = useContext(WishlistContext);
  if (!context) throw new Error('useWishlist must be used inside WishlistProvider.');
  return context;
}
