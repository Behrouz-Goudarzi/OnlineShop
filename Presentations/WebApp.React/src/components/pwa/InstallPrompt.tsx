import { useEffect, useState } from 'react';
import { INSTALL_DISMISS_KEY, rememberPromptDismissal, wasPromptDismissedRecently } from './promptPreferences';
import {
  getInstallAvailability,
  isIosInstallFlow,
  requestAppInstall,
  subscribeInstallAvailability,
  type InstallAvailability
} from '../../pwa/installPrompt';

/** Shows a first install offer when the browser allows it; the drawer keeps a permanent entry. */
export function InstallPrompt({ persistent = false }: { persistent?: boolean }) {
  const [availability, setAvailability] = useState<InstallAvailability>(() => getInstallAvailability());
  const [dismissed, setDismissed] = useState(() => wasPromptDismissedRecently(INSTALL_DISMISS_KEY));
  const [showHelp, setShowHelp] = useState(false);
  const iosHint = availability === 'manual' && isIosInstallFlow();

  useEffect(() => subscribeInstallAvailability(() => setAvailability(getInstallAvailability())), []);

  if (availability === 'installed') return null;

  if (persistent) return (
    <div className="side-nav-install">
      <button type="button" className="button button-secondary full-width" onClick={() => {
        if (availability !== 'promptable') {
          setShowHelp((current) => !current);
          return;
        }
        void requestAppInstall().then((result) => {
          if (result === 'unavailable') setShowHelp(true);
        });
      }}>
        نصب فروشگاه
      </button>
      {showHelp ? <p role="status">{iosHint
        ? 'در Safari، «اشتراک‌گذاری» و سپس «افزودن به صفحهٔ اصلی» را بزنید.'
        : 'در منوی مرورگر، «نصب برنامه» یا «افزودن به صفحهٔ اصلی» را انتخاب کنید.'}</p> : null}
    </div>
  );

  if (dismissed || (availability !== 'promptable' && !iosHint)) return null;

  function dismiss(): void {
    rememberPromptDismissal(INSTALL_DISMISS_KEY);
    setDismissed(true);
  }

  return (
    <div className="pwa-install" role="region" aria-label="نصب فروشگاه">
      <div>
        <strong>فروشگاه را روی گوشی نصب کنید</strong>
        <p>{iosHint
          ? 'در Safari دکمهٔ اشتراک‌گذاری را بزنید و «افزودن به صفحهٔ اصلی» را انتخاب کنید.'
          : 'دسترسی سریع‌تر، حتی هنگام قطع اینترنت.'}</p>
      </div>
      <div className="pwa-install-actions">
        {availability === 'promptable' ? (
          <button type="button" className="pwa-toast-primary" onClick={() => {
            void requestAppInstall().then((result) => {
              if (result === 'dismissed') dismiss();
              setAvailability(getInstallAvailability());
            });
          }}>نصب</button>
        ) : null}
        <button type="button" className="pwa-toast-ghost" onClick={dismiss}>بعداً</button>
        <button type="button" className="pwa-prompt-close" aria-label="بستن پیام نصب" onClick={dismiss}>×</button>
      </div>
    </div>
  );
}
