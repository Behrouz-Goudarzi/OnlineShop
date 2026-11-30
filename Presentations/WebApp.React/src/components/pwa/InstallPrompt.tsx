import { useEffect, useState } from 'react';

interface InstallEvent extends Event {
  prompt: () => Promise<void>;
  userChoice: Promise<{ outcome: 'accepted' | 'dismissed' }>;
}

const DISMISS_KEY = 'shop:install-dismissed-at';
const DISMISS_DAYS = 14;

function recentlyDismissed(): boolean {
  try {
    const raw = window.localStorage.getItem(DISMISS_KEY);
    if (!raw) return false;
    const at = Number(raw);
    return Number.isFinite(at) && Date.now() - at < DISMISS_DAYS * 24 * 60 * 60 * 1000;
  } catch {
    return false;
  }
}

/** Offers the browser install prompt once, and remembers a refusal for two weeks. */
export function InstallPrompt() {
  const [event, setEvent] = useState<InstallEvent | null>(null);
  const [iosHint, setIosHint] = useState(false);

  useEffect(() => {
    if (window.matchMedia?.('(display-mode: standalone)').matches || recentlyDismissed()) return;
    const isIos = /iphone|ipad|ipod/i.test(window.navigator.userAgent) ||
      (window.navigator.platform === 'MacIntel' && window.navigator.maxTouchPoints > 1);
    if (isIos && !(window.navigator as Navigator & { standalone?: boolean }).standalone) setIosHint(true);

    function onBeforeInstall(promptEvent: Event) {
      promptEvent.preventDefault();
      setEvent(promptEvent as InstallEvent);
    }
    window.addEventListener('beforeinstallprompt', onBeforeInstall);
    return () => window.removeEventListener('beforeinstallprompt', onBeforeInstall);
  }, []);

  if (iosHint) return (
    <div className="pwa-install" role="region" aria-label="نصب فروشگاه">
      <div><strong>فروشگاه را روی گوشی نصب کنید</strong><p>از دکمهٔ اشتراک‌گذاری مرورگر، «افزودن به صفحهٔ اصلی» را انتخاب کنید.</p></div>
      <button type="button" className="pwa-toast-ghost" onClick={() => setIosHint(false)}>بستن</button>
    </div>
  );
  if (!event) return null;

  return (
    <div className="pwa-install" role="region" aria-label="نصب فروشگاه">
      <div>
        <strong>فروشگاه را روی گوشی نصب کنید</strong>
        <p>دسترسی سریع‌تر، حتی وقتی اینترنت قطع است.</p>
      </div>
      <div className="pwa-install-actions">
        <button
          type="button"
          className="pwa-toast-primary"
          onClick={async () => {
            await event.prompt();
            await event.userChoice;
            setEvent(null);
          }}
        >
          نصب
        </button>
        <button
          type="button"
          className="pwa-toast-ghost"
          onClick={() => {
            try {
              window.localStorage.setItem(DISMISS_KEY, String(Date.now()));
            } catch {
              // Ignore storage failures.
            }
            setEvent(null);
          }}
        >
          بعداً
        </button>
      </div>
    </div>
  );
}
