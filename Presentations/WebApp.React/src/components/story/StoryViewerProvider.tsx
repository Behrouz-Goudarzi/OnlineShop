import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import type { StorySummary } from '../../api/types';
import { StoryViewer } from './StoryViewer';

export interface StoryOpenOptions {
  /** The rail the user tapped, so the viewer can offer the next story in the same list. */
  list?: StorySummary[];
}

interface StorySession {
  slug: string;
  list: StorySummary[];
}

interface StoryViewerApi {
  activeSlug: string | null;
  open: (slug: string, options?: StoryOpenOptions) => void;
  close: () => void;
}

const StoryViewerContext = createContext<StoryViewerApi | null>(null);

export function storyPath(slug: string): string {
  return `/stories/${encodeURIComponent(slug)}`;
}

/**
 * Owns the single full-screen story player for the whole app. Opening a story from a
 * rail or the story index covers the current page in place, with no navigation and no
 * reload, so the page behind keeps its scroll position. A shared /stories/{slug} link
 * still lands in the same player through StoryRoute.
 */
export function StoryViewerProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<StorySession | null>(null);
  const openedAtRef = useRef<string | null>(null);
  const navigate = useNavigate();
  const location = useLocation();

  const open = useCallback((slug: string, options?: StoryOpenOptions) => {
    if (!slug) return;
    openedAtRef.current = location.pathname;
    setSession((current) => (current?.slug === slug ? current : { slug, list: options?.list ?? [] }));
  }, [location.pathname]);

  const close = useCallback(() => {
    setSession(null);
    // A shared link needs somewhere to land; an in-place open just uncovers the page.
    if (location.pathname.startsWith('/stories/')) navigate('/stories', { replace: true });
  }, [location.pathname, navigate]);

  // Following a link from inside the player (a product, the cart) dismisses it.
  useEffect(() => {
    if (!session) return;
    if (openedAtRef.current !== null && location.pathname !== openedAtRef.current) setSession(null);
  }, [location.pathname, session]);

  const api = useMemo<StoryViewerApi>(
    () => ({ activeSlug: session?.slug ?? null, open, close }),
    [session?.slug, open, close]
  );

  return (
    <StoryViewerContext.Provider value={api}>
      {children}
      {session ? (
        <StoryViewer
          key={session.slug}
          slug={session.slug}
          list={session.list}
          onClose={close}
          onOpenStory={(slug) => open(slug, { list: session.list })}
        />
      ) : null}
    </StoryViewerContext.Provider>
  );
}

export function useStoryViewer(): StoryViewerApi {
  const context = useContext(StoryViewerContext);
  if (!context) throw new Error('useStoryViewer must be used inside StoryViewerProvider.');
  return context;
}
