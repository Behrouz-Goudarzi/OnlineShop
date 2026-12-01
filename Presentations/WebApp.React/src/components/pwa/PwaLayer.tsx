import { useEffect, useState } from 'react';
import { registerServiceWorker } from '../../pwa/register';
import { InstallPrompt } from './InstallPrompt';
import { UpdateToast } from './UpdateToast';
import { useTheme } from '../../state/ThemeProvider';
import { useCart } from '../../state/CartProvider';
import { UPDATE_DISMISS_KEY, wasPromptDismissedRecently } from './promptPreferences';

/** Mounts the service worker lifecycle UI: install offer and new-version notice. */
export function PwaLayer() {
  const [updateReady, setUpdateReady] = useState(false);
  const [online, setOnline] = useState(() => navigator.onLine);
  const { theme } = useTheme();
  const { itemCount, pendingSyncCount, syncNotice } = useCart();

  useEffect(() => {
    registerServiceWorker(() => {
      if (!wasPromptDismissedRecently(UPDATE_DISMISS_KEY)) setUpdateReady(true);
    });
  }, []);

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
      {updateReady ? <UpdateToast onDismiss={() => setUpdateReady(false)} /> : null}
    </>
  );
}
