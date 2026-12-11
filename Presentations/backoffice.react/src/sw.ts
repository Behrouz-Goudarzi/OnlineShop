/// <reference lib="webworker" />
import { clientsClaim } from 'workbox-core';
import { createHandlerBoundToURL, precacheAndRoute, cleanupOutdatedCaches } from 'workbox-precaching';
import { NavigationRoute, registerRoute } from 'workbox-routing';
import { isCachedAppRoute, isNetworkOnlyAppRoute } from './pwa/appShellRoutes';

declare let self: ServiceWorkerGlobalScope & { __WB_MANIFEST: Array<string | { url: string; revision: string | null }> };

precacheAndRoute(self.__WB_MANIFEST);
cleanupOutdatedCaches();
clientsClaim();

self.addEventListener('push', (event) => {
  event.waitUntil(self.registration.showNotification('پشتیبانی آنلاین', {
    body: 'پیام تازه‌ای در صندوق پشتیبانی دارید.',
    tag: 'support-message'
  }));
});

self.addEventListener('notificationclick', (event) => {
  if (event.notification.tag !== 'support-message') return;
  event.notification.close();
  event.waitUntil(self.clients.openWindow('/support'));
});

// Keep authenticated API responses and user data network-only.
const appShell = createHandlerBoundToURL('/index.html');
const offlinePage = createHandlerBoundToURL('/offline.html');

registerRoute(new NavigationRoute(async (context) => {
  const pathname = new URL(context.request.url).pathname;
  const networkOnly = isNetworkOnlyAppRoute(pathname);
  if (!isCachedAppRoute(pathname) || networkOnly) {
    try {
      return networkOnly
        ? await fetch(context.request, { cache: 'no-store' })
        : await fetch(context.request);
    } catch {
      return offlinePage(context);
    }
  }

  try {
    return await appShell(context);
  } catch {
    return offlinePage(context);
  }
}, {
  denylist: [/^\/api\//]
}));

self.addEventListener('message', (event) => {
  if (event.data?.type === 'SKIP_WAITING') void self.skipWaiting();
});

self.addEventListener('sync', (event) => {
  const syncEvent = event as ExtendableEvent & { tag?: string };
  if (syncEvent.tag !== 'backoffice-pos-sales') return;
  syncEvent.waitUntil(self.clients.matchAll({ type: 'window', includeUncontrolled: true }).then((windows) => {
    for (const client of windows) client.postMessage({ type: 'POS_SALES_SYNC_REQUIRED' });
  }));
});
