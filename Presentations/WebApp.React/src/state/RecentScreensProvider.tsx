import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { useLocation } from 'react-router-dom';
import { screenFor } from '../navigation/links';
import type { IconName } from '../icons/Icon';

export interface RecentScreen {
  path: string;
  title: string;
  icon: IconName;
  description?: string;
}

const STORAGE_KEY = 'shop:recent-screens';
const MAX_SCREENS = 4;
const SKIPPED = ['/login', '/payment/callback', '/checkout'];

interface RecentScreensValue {
  recent: RecentScreen[];
  clear: () => void;
}

const RecentScreensContext = createContext<RecentScreensValue>({ recent: [], clear: () => undefined });

function read(): RecentScreen[] {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    const parsed = raw ? (JSON.parse(raw) as unknown) : [];
    if (!Array.isArray(parsed)) return [];
    return parsed
      .filter((item): item is RecentScreen =>
        typeof item === 'object' && item !== null &&
        typeof (item as RecentScreen).path === 'string' &&
        typeof (item as RecentScreen).title === 'string' &&
        typeof (item as RecentScreen).icon === 'string')
      .slice(0, MAX_SCREENS);
  } catch {
    return [];
  }
}

/**
 * Remembers the last few screens the shopper actually visited, so the side navigation
 * can show them as a small stack and bring them back with one tap.
 */
export function RecentScreensProvider({ children }: { children: ReactNode }) {
  const { pathname } = useLocation();
  const [recent, setRecent] = useState<RecentScreen[]>(read);

  useEffect(() => {
    if (SKIPPED.some((path) => pathname.startsWith(path))) return;
    const screen = { path: pathname, ...screenFor(pathname) };
    setRecent((current) => {
      const next = [screen, ...current.filter((item) => item.path !== screen.path)].slice(0, MAX_SCREENS);
      try {
        window.localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
      } catch {
        // Private mode can block storage; the stack still works for this session.
      }
      return next;
    });
  }, [pathname]);

  const value = useMemo<RecentScreensValue>(
    () => ({
      recent,
      clear: () => {
        setRecent([]);
        try {
          window.localStorage.removeItem(STORAGE_KEY);
        } catch {
          // Ignore blocked storage.
        }
      }
    }),
    [recent]
  );

  return <RecentScreensContext.Provider value={value}>{children}</RecentScreensContext.Provider>;
}

export function useRecentScreens(): RecentScreensValue {
  return useContext(RecentScreensContext);
}
