import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';

const STORAGE_KEY = 'onlineshop.compare';
const MAX_ITEMS = 4;

interface CompareContextValue {
  ids: string[];
  has: (productId: string) => boolean;
  toggle: (productId: string) => void;
  remove: (productId: string) => void;
  clear: () => void;
}

const CompareContext = createContext<CompareContextValue | null>(null);

function readStored(): string[] {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    const parsed = raw ? (JSON.parse(raw) as unknown) : [];
    return Array.isArray(parsed) ? parsed.filter((value): value is string => typeof value === 'string').slice(0, MAX_ITEMS) : [];
  } catch {
    return [];
  }
}

export function CompareProvider({ children }: { children: ReactNode }) {
  const [ids, setIds] = useState<string[]>(readStored);

  useEffect(() => {
    try {
      window.localStorage.setItem(STORAGE_KEY, JSON.stringify(ids));
    } catch {
      // Comparison is a convenience; blocked storage only loses it on reload.
    }
  }, [ids]);

  const toggle = useCallback((productId: string) => {
    setIds((current) => current.includes(productId)
      ? current.filter((id) => id !== productId)
      : current.length >= MAX_ITEMS ? current : [...current, productId]);
  }, []);

  const value = useMemo<CompareContextValue>(() => ({
    ids,
    has: (productId) => ids.includes(productId),
    toggle,
    remove: (productId) => setIds((current) => current.filter((id) => id !== productId)),
    clear: () => setIds([])
  }), [ids, toggle]);

  return <CompareContext.Provider value={value}>{children}</CompareContext.Provider>;
}

export function useCompare(): CompareContextValue {
  const context = useContext(CompareContext);
  if (!context) throw new Error('useCompare must be used inside CompareProvider.');
  return context;
}
