import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { screenFor } from '../navigation/links';
import type { IconName } from '../icons/Icon';

export interface TrailEntry {
  path: string;
  title: string;
  icon: IconName;
  description: string;
}

interface HistoryTrailValue {
  /** The screen the shopper came from, when there is one. */
  back: TrailEntry | null;
  /** The screen they returned from, when they went back at least once. */
  forward: TrailEntry | null;
  goBack: () => void;
  goForward: () => void;
}

const HistoryTrailContext = createContext<HistoryTrailValue>({
  back: null,
  forward: null,
  goBack: () => undefined,
  goForward: () => undefined
});

const MAX_ENTRIES = 40;

/**
 * Keeps a small trail of the screens visited in this tab. The browser does not expose
 * its history stack, so the direction is read from the address: a step to the entry
 * before the current one is a Back, a step to the entry after it is a Forward.
 */
export function HistoryTrailProvider({ children }: { children: ReactNode }) {
  const location = useLocation();
  const navigate = useNavigate();
  const stackRef = useRef<TrailEntry[]>([]);
  const indexRef = useRef(-1);
  const [edges, setEdges] = useState<{ back: TrailEntry | null; forward: TrailEntry | null }>({
    back: null,
    forward: null
  });

  useEffect(() => {
    const path = location.pathname + location.search;
    const stack = stackRef.current;
    let index = indexRef.current;
    if (index >= 0 && stack[index]?.path === path) return;

    if (index > 0 && stack[index - 1]?.path === path) {
      index -= 1;
    } else if (index >= 0 && stack[index + 1]?.path === path) {
      index += 1;
    } else {
      stack.splice(index + 1);
      stack.push({ path, ...screenFor(location.pathname) });
      if (stack.length > MAX_ENTRIES) stack.shift();
      index = stack.length - 1;
    }

    indexRef.current = index;
    setEdges({ back: stack[index - 1] ?? null, forward: stack[index + 1] ?? null });
  }, [location.pathname, location.search]);

  const goBack = useCallback(() => navigate(-1), [navigate]);
  const goForward = useCallback(() => navigate(1), [navigate]);
  const value = useMemo<HistoryTrailValue>(
    () => ({ back: edges.back, forward: edges.forward, goBack, goForward }),
    [edges.back, edges.forward, goBack, goForward]
  );

  return <HistoryTrailContext.Provider value={value}>{children}</HistoryTrailContext.Provider>;
}

export function useHistoryTrail(): HistoryTrailValue {
  return useContext(HistoryTrailContext);
}
