import { useEffect, useState } from 'react';
import { registerServiceWorker } from '../../pwa/register';
import { InstallPrompt } from './InstallPrompt';
import { UpdateToast } from './UpdateToast';
import { useTheme } from '../../state/ThemeProvider';

/** Mounts the service worker lifecycle UI: install offer and new-version notice. */
export function PwaLayer() {
  const [updateReady, setUpdateReady] = useState(false);
  const [online, setOnline] = useState(() => navigator.onLine);
  const { theme } = useTheme();

  useEffect(() => {
    registerServiceWorker(() => setUpdateReady(true));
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

  return (
    <>
      <InstallPrompt />
      {!online ? <div className="pwa-toast" role="status" aria-live="polite">اتصال اینترنت برقرار نیست؛ برخی اطلاعات ممکن است قدیمی باشند.</div> : null}
      {updateReady ? <UpdateToast onDismiss={() => setUpdateReady(false)} /> : null}
    </>
  );
}
