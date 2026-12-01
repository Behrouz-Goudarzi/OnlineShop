import { useCallback, useEffect, useState } from 'react';
import { INSTALL_DISMISS_KEY, PROMPT_AUTO_DISMISS_MS, rememberPromptDismissal, wasPromptDismissedRecently } from './promptPreferences';

interface InstallEvent extends Event {
  prompt: () => Promise<void>;
  userChoice: Promise<{ outcome: 'accepted' | 'dismissed' }>;
}

/** Offers the browser install prompt once and pauses reminders for seven days after dismissal. */
export function InstallPrompt() {
  const [event, setEvent] = useState<InstallEvent | null>(null);
  const [iosHint, setIosHint] = useState(false);

  useEffect(() => {
    if (window.matchMedia?.('(display-mode: standalone)').matches || wasPromptDismissedRecently(INSTALL_DISMISS_KEY)) return;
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

  const dismiss = useCallback(() => {
    rememberPromptDismissal(INSTALL_DISMISS_KEY);
    setEvent(null);
    setIosHint(false);
  }, []);

  useEffect(() => {
    if (!event && !iosHint) return;
    const timer = window.setTimeout(dismiss, PROMPT_AUTO_DISMISS_MS);
    return () => window.clearTimeout(timer);
  }, [dismiss, event, iosHint]);

  if (iosHint) return (
    <div className="pwa-install" role="region" aria-label="نصب فروشگاه">
      <div><strong>فروشگاه را روی گوشی نصب کنید</strong><p>از دکمهٔ اشتراک‌گذاری مرورگر، «افزودن به صفحهٔ اصلی» را انتخاب کنید.</p></div>
      <button type="button" className="pwa-prompt-close" aria-label="بستن پیام نصب" onClick={dismiss}>×</button>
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
            const choice = await event.userChoice;
            if (choice.outcome === 'dismissed') rememberPromptDismissal(INSTALL_DISMISS_KEY);
            setEvent(null);
          }}
        >
          نصب
        </button>
        <button
          type="button"
          className="pwa-toast-ghost"
          onClick={() => {
            dismiss();
          }}
        >
          بعداً
        </button>
        <button type="button" className="pwa-prompt-close" aria-label="بستن پیام نصب" onClick={dismiss}>×</button>
      </div>
    </div>
  );
}
