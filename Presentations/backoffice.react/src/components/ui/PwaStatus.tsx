import { useEffect, useState } from 'react';
import styles from './PwaStatus.module.css';

type InstallPromptEvent = Event & { prompt: () => Promise<void>; userChoice: Promise<{ outcome: 'accepted' | 'dismissed' }> };

export function PwaStatus() {
  const [online, setOnline] = useState(navigator.onLine);
  const [installPrompt, setInstallPrompt] = useState<InstallPromptEvent | null>(null);
  const [registration, setRegistration] = useState<ServiceWorkerRegistration | null>(null);
  const [updateReady, setUpdateReady] = useState(false);

  useEffect(() => {
    const updateOnline = () => setOnline(navigator.onLine);
    const captureInstall = (event: Event) => {
      event.preventDefault();
      setInstallPrompt(event as InstallPromptEvent);
    };
    window.addEventListener('online', updateOnline);
    window.addEventListener('offline', updateOnline);
    window.addEventListener('beforeinstallprompt', captureInstall);
    if ('serviceWorker' in navigator) {
      void navigator.serviceWorker.register('/sw.js').then((registered) => {
        setRegistration(registered);
        if (registered.waiting) setUpdateReady(true);
        registered.addEventListener('updatefound', () => {
          const worker = registered.installing;
          worker?.addEventListener('statechange', () => {
            if (worker.state === 'installed' && navigator.serviceWorker.controller) setUpdateReady(true);
          });
        });
      }).catch(() => undefined);
      navigator.serviceWorker.addEventListener('controllerchange', () => window.location.reload());
    }
    return () => {
      window.removeEventListener('online', updateOnline);
      window.removeEventListener('offline', updateOnline);
      window.removeEventListener('beforeinstallprompt', captureInstall);
    };
  }, []);

  async function install() {
    if (!installPrompt) return;
    await installPrompt.prompt();
    await installPrompt.userChoice;
    setInstallPrompt(null);
  }

  const notices = !online || updateReady || installPrompt;
  if (!notices) return null;
  return <aside className={styles.status} aria-live="polite">
    {!online && <span>اتصال اینترنت برقرار نیست؛ اطلاعات پنل پس از اتصال دوباره دریافت می‌شود.</span>}
    {updateReady && <span>نسخه‌ی تازه‌ی پنل آماده است.</span>}
    {installPrompt && <button type="button" onClick={() => void install()}>نصب پنل</button>}
    {updateReady && <button type="button" onClick={() => {
      registration?.waiting?.postMessage({ type: 'SKIP_WAITING' });
      setUpdateReady(false);
    }}>به‌روزرسانی</button>}
  </aside>;
}
