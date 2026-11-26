/** Registers the storefront service worker and reports when a new build is waiting. */
export function registerServiceWorker(onUpdateReady: () => void): void {
  if (!('serviceWorker' in navigator) || import.meta.env.DEV) return;

  window.addEventListener('load', () => {
    navigator.serviceWorker
      .register('/sw.js', { scope: '/' })
      .then((registration) => {
        if (registration.waiting) onUpdateReady();

        registration.addEventListener('updatefound', () => {
          const installing = registration.installing;
          if (!installing) return;
          installing.addEventListener('statechange', () => {
            if (installing.state === 'installed' && navigator.serviceWorker.controller) onUpdateReady();
          });
        });
      })
      .catch(() => {
        // A failed registration must never break the storefront.
      });
  });
}

/** Tells the waiting worker to take over, then reloads once it controls the page. */
export function activateWaitingWorker(): void {
  navigator.serviceWorker?.getRegistration().then((registration) => {
    registration?.waiting?.postMessage({ type: 'SKIP_WAITING' });
  });
  navigator.serviceWorker?.addEventListener('controllerchange', () => window.location.reload(), { once: true });
}
