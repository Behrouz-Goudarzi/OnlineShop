/* OnlineShop storefront service worker: offline shell, fast repeat visits, safe data caching. */
const VERSION = 'v1';
const STATIC_CACHE = `shop-static-${VERSION}`;
const PAGE_CACHE = `shop-pages-${VERSION}`;
const DATA_CACHE = `shop-data-${VERSION}`;
const KEEP = new Set([STATIC_CACHE, PAGE_CACHE, DATA_CACHE]);

const PRECACHE = [
  '/',
  '/index.html',
  '/offline.html',
  '/manifest.webmanifest',
  '/icons/icon-192.png',
  '/icons/icon-512.png',
  '/icons/apple-touch-icon.png'
];

/* Only public catalogue data is cached; anything personal stays network-only. */
const CACHEABLE_API = [/\/api\/catalog\//, /\/api\/stories/, /\/api\/content\//, /\/api\/site-settings/, /\/api\/advertising\//];

self.addEventListener('install', (event) => {
  event.waitUntil(
    (async () => {
      const cache = await caches.open(STATIC_CACHE);
      await Promise.all(
        PRECACHE.map((url) =>
          cache.add(new Request(url, { cache: 'reload' })).catch(() => {
            /* One missing file must not abort the install. */
          })
        )
      );
    })()
  );
});

self.addEventListener('activate', (event) => {
  event.waitUntil(
    (async () => {
      const names = await caches.keys();
      await Promise.all(names.filter((name) => !KEEP.has(name)).map((name) => caches.delete(name)));
      await self.clients.claim();
    })()
  );
});

self.addEventListener('message', (event) => {
  if (event.data && event.data.type === 'SKIP_WAITING') self.skipWaiting();
});

function isCacheableApi(url) {
  return CACHEABLE_API.some((pattern) => pattern.test(url.pathname));
}

async function networkFirst(request, cacheName, timeoutMs) {
  const cache = await caches.open(cacheName);
  const network = fetch(request).then((response) => {
    if (response.ok) cache.put(request, response.clone());
    return response;
  });

  if (!timeoutMs) {
    try {
      return await network;
    } catch (error) {
      const cached = await cache.match(request);
      if (cached) return cached;
      throw error;
    }
  }

  try {
    return await Promise.race([
      network,
      new Promise((_, reject) => setTimeout(() => reject(new Error('timeout')), timeoutMs))
    ]);
  } catch (error) {
    const cached = await cache.match(request);
    if (cached) return cached;
    return network;
  }
}

async function staleWhileRevalidate(request, cacheName) {
  const cache = await caches.open(cacheName);
  const cached = await cache.match(request);
  const network = fetch(request)
    .then((response) => {
      if (response.ok) cache.put(request, response.clone());
      return response;
    })
    .catch(() => cached);
  return cached || network;
}

self.addEventListener('fetch', (event) => {
  const { request } = event;
  if (request.method !== 'GET') return;

  const url = new URL(request.url);
  if (url.protocol !== 'http:' && url.protocol !== 'https:') return;

  // Page navigations: fresh HTML when online, cached page or the offline screen when not.
  if (request.mode === 'navigate') {
    event.respondWith(
      (async () => {
        try {
          const response = await fetch(request);
          const cache = await caches.open(PAGE_CACHE);
          if (response.ok) cache.put(request, response.clone());
          return response;
        } catch {
          const cache = await caches.open(PAGE_CACHE);
          return (
            (await cache.match(request)) ||
            (await cache.match('/index.html')) ||
            (await caches.match('/offline.html'))
          );
        }
      })()
    );
    return;
  }

  // Public catalogue reads: quick when cached, refreshed in the background.
  if (isCacheableApi(url)) {
    event.respondWith(networkFirst(request, DATA_CACHE, 4000));
    return;
  }

  // Any other API call (cart, orders, auth) must always see the server.
  if (url.pathname.startsWith('/api/')) return;

  // Hashed bundles, styles, fonts and images.
  if (url.origin === self.location.origin) {
    event.respondWith(staleWhileRevalidate(request, STATIC_CACHE));
  }
});
