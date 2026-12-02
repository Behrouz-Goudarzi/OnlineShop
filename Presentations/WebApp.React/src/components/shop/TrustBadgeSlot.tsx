import { useEffect, useState } from 'react';
import type { PublicSiteSettings } from '../../api/types';

// Keep this origin aligned with script-src in public/web.config.
const TRUST_BADGE_ALLOWED_ORIGINS = new Set(['https://trust-badge-provider.example.invalid']);
let loadedScript: HTMLScriptElement | null = null;
let loadedUrl: string | null = null;
let consumers = 0;

function approvedScriptUrl(raw: string | null | undefined): string | null {
  if (!raw) return null;
  try {
    const parsed = new URL(raw);
    return parsed.protocol === 'https:' && !parsed.username && !parsed.password && TRUST_BADGE_ALLOWED_ORIGINS.has(parsed.origin) ? parsed.href : null;
  } catch { return null; }
}

/** Loads one CSP-allow-listed provider script and releases it after the last slot unmounts. */
export function TrustBadgeSlot({ settings, className }: { settings: PublicSiteSettings | null; className?: string }) {
  const [failed, setFailed] = useState(false);
  const scriptUrl = settings?.trustBadgeEnabled ? approvedScriptUrl(settings.trustBadgeScriptUrl) : null;

  useEffect(() => {
    setFailed(false);
    if (!scriptUrl) return;
    consumers += 1;
    if (loadedUrl !== scriptUrl) {
      loadedScript?.remove();
      loadedScript = null;
      loadedUrl = null;
    }
    if (!loadedScript) {
      const script = document.createElement('script');
      script.src = scriptUrl;
      script.async = true;
      script.dataset.trustBadge = 'true';
      script.onerror = () => setFailed(true);
      loadedScript = script;
      loadedUrl = scriptUrl;
      document.head.append(script);
    }
    return () => {
      consumers = Math.max(0, consumers - 1);
      if (consumers === 0) {
        loadedScript?.remove();
        loadedScript = null;
        loadedUrl = null;
      }
    };
  }, [scriptUrl]);

  if (!scriptUrl) return null;
  return <div id="trust-badge" className={className} aria-label="نشان اعتماد فروشگاه" aria-live="polite">
    {failed ? <span role="status">نشان اعتماد بارگذاری نشد.</span> : null}
  </div>;
}
