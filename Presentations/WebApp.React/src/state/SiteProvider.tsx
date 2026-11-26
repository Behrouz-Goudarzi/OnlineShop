import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { getSiteSettings } from '../api/resources/site/actions/getSiteSettings';
import type { PublicSiteSettings } from '../api/types';

interface SiteContextValue {
  settings: PublicSiteSettings | null;
  loading: boolean;
}

const SiteContext = createContext<SiteContextValue>({ settings: null, loading: true });

/**
 * One fetch of the public site settings for the whole tree: branding, SEO defaults,
 * canonical base and contact details are read by the shell, the footer and every page head.
 */
export function SiteProvider({ children }: { children: ReactNode }) {
  const [settings, setSettings] = useState<PublicSiteSettings | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const controller = new AbortController();
    getSiteSettings(controller.signal)
      .then((value) => {
        setSettings(value);
        setLoading(false);
      })
      .catch(() => {
        setSettings(null);
        setLoading(false);
      });
    return () => controller.abort();
  }, []);

  const value = useMemo(() => ({ settings, loading }), [settings, loading]);
  return <SiteContext.Provider value={value}>{children}</SiteContext.Provider>;
}

export function useSite(): SiteContextValue {
  return useContext(SiteContext);
}
