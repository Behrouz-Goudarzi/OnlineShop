import { useEffect, useState } from 'react';
import { registerServiceWorker } from '../../pwa/register';
import { InstallPrompt } from './InstallPrompt';
import { UpdateToast } from './UpdateToast';

/** Mounts the service worker lifecycle UI: install offer and new-version notice. */
export function PwaLayer() {
  const [updateReady, setUpdateReady] = useState(false);

  useEffect(() => {
    registerServiceWorker(() => setUpdateReady(true));
  }, []);

  return (
    <>
      <InstallPrompt />
      {updateReady ? <UpdateToast onDismiss={() => setUpdateReady(false)} /> : null}
    </>
  );
}
