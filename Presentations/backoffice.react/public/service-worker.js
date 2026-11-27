/*
 * Cutover helper for the admin subdomain.
 *
 * The Blazor BackOffice registered its own service worker here. Browsers that installed it
 * would keep serving the cached Blazor shell after the React build replaced the files on
 * disk. This worker takes over that registration, deletes every cache and unregisters
 * itself, so the next navigation loads the React admin from the network.
 *
 * The React admin does not register a service worker, so for new visitors this file is
 * never fetched.
 */
self.addEventListener('install', () => {
  self.skipWaiting();
});

self.addEventListener('activate', (event) => {
  event.waitUntil(
    (async () => {
      const keys = await caches.keys();
      await Promise.all(keys.map((key) => caches.delete(key)));
      await self.registration.unregister();
      const clients = await self.clients.matchAll({ type: 'window' });
      for (const client of clients) {
        try {
          await client.navigate(client.url);
        } catch {
          // A client that is closing cannot be reloaded; the next visit is already clean.
        }
      }
    })()
  );
});
