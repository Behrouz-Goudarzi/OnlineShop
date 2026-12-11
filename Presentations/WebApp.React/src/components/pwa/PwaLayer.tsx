import { useEffect, useState } from 'react';
import { registerServiceWorker } from '../../pwa/register';
import { InstallPrompt } from './InstallPrompt';
import { UpdateToast } from './UpdateToast';
import { useTheme } from '../../state/ThemeProvider';
import { useCart } from '../../state/CartProvider';
import { PROMPT_AUTO_DISMISS_MS } from './promptPreferences';

const UPDATE_DISMISSED_PREFIX = 'shop:update-dismissed:';

function wasUpdateDismissed(revision: string | null): boolean {
  if (!revision) return false;
  try {
    return window.sessionStorage.getItem(`${UPDATE_DISMISSED_PREFIX}${revision}`) === '1';
  } catch {
    return false;
  }
}

function rememberUpdateDismissal(revision: string | null): void {
  if (!revision) return;
  try {
    window.sessionStorage.setItem(`${UPDATE_DISMISSED_PREFIX}${revision}`, '1');
  } catch {
    // If session storage is unavailable, keep offering the update rather than hiding later builds.
  }
}

/** Mounts the service worker lifecycle UI: install offer and new-version notice. */
export function PwaLayer() {
  const [pendingUpdate, setPendingUpdate] = useState<{ revision: string | null } | null>(null);
  const [showUpdateNotice, setShowUpdateNotice] = useState(false);
  const [online, setOnline] = useState(() => navigator.onLine);
  const { theme } = useTheme();
  const { itemCount, pendingSyncCount, syncNotice } = useCart();

  useEffect(() => {
    registerServiceWorker((revision) => {
      if (!wasUpdateDismissed(revision)) {
        setPendingUpdate({ revision });
        setShowUpdateNotice(true);
      }
    });
  }, []);

  useEffect(() => {
    if (!showUpdateNotice) return;
    const timer = window.setTimeout(() => setShowUpdateNotice(false), PROMPT_AUTO_DISMISS_MS);
    return () => window.clearTimeout(timer);
  }, [pendingUpdate, showUpdateNotice]);

  useEffect(() => {
    const color = theme === 'dark' ? '#14170f' : '#f7f4ee';
    document.querySelectorAll<HTMLMetaElement>('meta[name="theme-color"]').forEach((meta) => { meta.content = color; });
  }, [theme]);

  useEffect(() => {
    const update = () => setOnline(navigator.onLine);
    window.addEventListener('online', update);
    window.addEventListener('offline', update);
    return () => { window.removeEventListener('online', update); window.removeEventListener('offline', update); };
  }, []);

  useEffect(() => {
    const badge = navigator as Navigator & {
      setAppBadge?: (count?: number) => Promise<void>;
      clearAppBadge?: () => Promise<void>;
    };
    const update = itemCount > 0 ? badge.setAppBadge?.(itemCount) : badge.clearAppBadge?.();
    void Promise.resolve(update).catch(() => {});
  }, [itemCount]);

  return (
    <>
      <InstallPrompt />
      {!online || pendingSyncCount > 0 ? (
        <div className="pwa-toast" role="status" aria-live="polite">
          {pendingSyncCount > 0
            ? `${syncNotice ?? 'آیتم‌های سبد در صف انتظار هستند.'} (${new Intl.NumberFormat('fa-IR').format(pendingSyncCount)})`
            : 'اتصال اینترنت برقرار نیست؛ برخی اطلاعات ممکن است قدیمی باشند.'}
        </div>
      ) : null}
      {showUpdateNotice && pendingUpdate ? (
        <div className="pwa-toast pwa-update-toast" role="status" aria-live="polite">
          نسخهٔ تازهٔ فروشگاه آماده است؛ پیوند به‌روزرسانی زیر سربرگ قرار دارد.
        </div>
      ) : null}
      {pendingUpdate ? (
        <UpdateToast
          key={pendingUpdate.revision ?? 'unknown'}
          onDismiss={() => {
            rememberUpdateDismissal(pendingUpdate.revision);
            setPendingUpdate(null);
          }}
        />
      ) : null}
    </>
  );
}
