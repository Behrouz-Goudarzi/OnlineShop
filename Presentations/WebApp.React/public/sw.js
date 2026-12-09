/* OnlineShop storefront service worker: offline shell, fast repeat visits, safe data caching. */
const CACHE_REVISION = '__BUILD_REVISION__';
const STATIC_CACHE = `shop-static-${CACHE_REVISION}`;
const PAGE_CACHE = `shop-pages-${CACHE_REVISION}`;
const DATA_CACHE = `shop-data-${CACHE_REVISION}`;
const IMAGE_CACHE = `shop-images-${CACHE_REVISION}`;
const KEEP = new Set([STATIC_CACHE, PAGE_CACHE, DATA_CACHE, IMAGE_CACHE]);
const IMAGE_CACHE_MAX_ENTRIES = 100;
const IMAGE_CACHE_MAX_BYTES = 25 * 1024 * 1024;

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
const NEVER_CACHE_API = [/^\/api\/cart(?:\/|$)/, /^\/api\/identity(?:\/|$)/, /^\/api\/orders(?:\/|$)/, /^\/api\/payments(?:\/|$)/];
const NETWORK_ONLY_PAGES = ['/account', '/orders', '/wishlist'];
const CART_QUEUE_DB = 'onlineshop-private-browser-data';
const CART_QUEUE_STORE = 'pending-cart-adds';

function openCartQueue() {
  return new Promise((resolve, reject) => {
    const request = indexedDB.open(CART_QUEUE_DB, 1);
    request.onupgradeneeded = () => {
      if (!request.result.objectStoreNames.contains(CART_QUEUE_STORE)) request.result.createObjectStore(CART_QUEUE_STORE, { keyPath: 'id' });
    };
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
}

function readCartQueue(database) {
  return new Promise((resolve, reject) => {
    const request = database.transaction(CART_QUEUE_STORE, 'readonly').objectStore(CART_QUEUE_STORE).getAll();
    request.onsuccess = () => resolve(request.result.sort((left, right) => left.addedAt - right.addedAt));
    request.onerror = () => reject(request.error);
  });
}

function changeCartQueue(database, operation) {
  return new Promise((resolve, reject) => {
    const transaction = database.transaction(CART_QUEUE_STORE, 'readwrite');
    operation(transaction.objectStore(CART_QUEUE_STORE));
    transaction.oncomplete = () => resolve();
    transaction.onerror = () => reject(transaction.error);
    transaction.onabort = () => reject(transaction.error);
  });
}

async function syncQueuedCartAdds() {
  const database = await openCartQueue();
  let remaining = 0;
  let rejected = 0;
  const syncedCartIds = new Set();
  const rejectedCartIds = new Set();
  try {
    const queue = await readCartQueue(database);
    remaining = queue.length;
    for (const item of queue) {
      if (item.owner?.kind !== 'guest') continue;
      if (item.failure) { rejected++; rejectedCartIds.add(item.cartId); continue; }
      const response = await fetch(new URL('/api/cart/items', item.apiBaseUrl), {
        method: 'POST',
        headers: {
          Accept: 'application/json',
          'Content-Type': 'application/json',
          'X-Cart-Id': item.cartId,
          'Idempotency-Key': item.id
        },
        body: JSON.stringify({ productId: item.productId, quantity: item.quantity }),
        credentials: 'omit',
        referrerPolicy: 'no-referrer'
      });
      if (response.ok) {
        await changeCartQueue(database, (store) => store.delete(item.id));
        remaining--;
        syncedCartIds.add(item.cartId);
      }
      else if (response.status >= 400 && response.status < 500 && ![408, 409, 429].includes(response.status)) {
        await changeCartQueue(database, (store) => store.put({ ...item, failure: 'rejected' }));
        rejected++;
        rejectedCartIds.add(item.cartId);
      } else throw new Error(`Cart sync temporarily failed (${response.status}).`);
    }
    remaining = (await readCartQueue(database)).length;
  } finally {
    database.close();
    const clients = await self.clients.matchAll({ type: 'window', includeUncontrolled: true });
    for (const client of clients) client.postMessage({
      type: 'CART_SYNC_UPDATED', remaining, rejected,
      syncedCartIds: [...syncedCartIds], rejectedCartIds: [...rejectedCartIds]
    });
  }
}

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
      await Promise.all(names.filter((name) => name.startsWith('shop-') && !KEEP.has(name)).map((name) => caches.delete(name)));
      if (self.registration.navigationPreload) await self.registration.navigationPreload.enable().catch(() => {});
      await self.clients.claim();
    })()
  );
});

self.addEventListener('message', (event) => {
  if (event.data && event.data.type === 'GET_BUILD_REVISION') {
    event.ports?.[0]?.postMessage({ type: 'BUILD_REVISION', revision: CACHE_REVISION });
  }
  if (event.data && event.data.type === 'SKIP_WAITING') self.skipWaiting();
  if (event.data && event.data.type === 'SYNC_CART_ADDS') event.waitUntil(syncQueuedCartAdds());
});

self.addEventListener('sync', (event) => {
  if (event.tag === 'shop-cart-adds') event.waitUntil(syncQueuedCartAdds());
});

function isCacheableApi(url) {
  return CACHEABLE_API.some((pattern) => pattern.test(url.pathname));
}

function isNeverCacheApi(url) {
  return NEVER_CACHE_API.some((pattern) => pattern.test(url.pathname));
}

function isNetworkOnlyPage(url) {
  return NETWORK_ONLY_PAGES.some((path) => url.pathname === path || url.pathname.startsWith(`${path}/`));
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
    return new Response(JSON.stringify({ message: 'اتصال اینترنت در دسترس نیست.' }), {
      status: 503,
      headers: { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store' }
    });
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

async function trimImageCache(cache) {
  const keys = await cache.keys();
  const entries = await Promise.all(keys.map(async (request) => {
    const response = await cache.match(request);
    return { request, size: Number(response?.headers.get('X-Shop-Cache-Size')) || 0 };
  }));
  let totalBytes = entries.reduce((total, entry) => total + entry.size, 0);
  let entryCount = entries.length;
  for (const entry of entries) {
    if (entryCount <= IMAGE_CACHE_MAX_ENTRIES && totalBytes <= IMAGE_CACHE_MAX_BYTES) break;
    await cache.delete(entry.request);
    entryCount--;
    totalBytes -= entry.size;
  }
}

async function cacheFirstImage(request, finishBackground) {
  let cacheUpdateStarted = false;
  try {
    const cache = await caches.open(IMAGE_CACHE);
    const cached = await cache.match(request);
    if (cached) {
      cacheUpdateStarted = true;
      void cache.delete(request)
        .then(() => cache.put(request, cached.clone()))
        .then(() => trimImageCache(cache))
        .catch(() => {})
        .finally(finishBackground);
      return cached;
    }

    const response = await fetch(request);
    if (response.status !== 200 || response.type === 'opaque' || /(?:private|no-store)/i.test(response.headers.get('Cache-Control') ?? '')) return response;
    const declaredSize = Number(response.headers.get('Content-Length'));
    const size = Number.isFinite(declaredSize) && declaredSize > 0
      ? declaredSize
      : (await response.clone().arrayBuffer()).byteLength;
    if (size > IMAGE_CACHE_MAX_BYTES) return response;

    const headers = new Headers(response.headers);
    headers.set('X-Shop-Cache-Size', String(size));
    const cacheResponse = new Response(response.clone().body, {
      status: response.status,
      statusText: response.statusText,
      headers
    });
    cacheUpdateStarted = true;
    void cache.put(request, cacheResponse)
      .then(() => trimImageCache(cache))
      .catch(() => {})
      .finally(finishBackground);
    return response;
  } finally {
    if (!cacheUpdateStarted) finishBackground();
  }
}

self.addEventListener('fetch', (event) => {
  const { request } = event;
  if (request.method !== 'GET') return;

  const url = new URL(request.url);
  if (url.protocol !== 'http:' && url.protocol !== 'https:') return;
  if (request.headers.has('Authorization')) return;

  // Personal and transaction endpoints are always network-only, even if a future
  // public API rule is broadened.
  if (url.pathname.startsWith('/api/') && isNeverCacheApi(url)) return;

  // Account pages must not reuse HTML cached while another user was signed in.
  if (isNetworkOnlyPage(url)) {
    if (request.mode === 'navigate') {
      event.respondWith(
        fetch(request, { cache: 'no-store' }).catch(() => new Response('This private page is unavailable while offline.', {
          status: 503,
          headers: { 'Content-Type': 'text/plain; charset=utf-8', 'Cache-Control': 'no-store' }
        }))
      );
    }
    return;
  }

  // Page navigations: fresh HTML when online, cached page or the offline screen when not.
  if (request.mode === 'navigate') {
    event.respondWith(
      (async () => {
        try {
          const response = (await event.preloadResponse) || await fetch(request);
          const cache = await caches.open(PAGE_CACHE);
          if (response.ok) cache.put(request, response.clone());
          return response;
        } catch {
          const cache = await caches.open(PAGE_CACHE);
          return (
            (await cache.match(request)) ||
            (await caches.match('/index.html')) ||
            (await caches.match('/offline.html'))
          );
        }
      })()
    );
    return;
  }

  // Public catalogue reads: quick when cached, refreshed in the background.
  if (isCacheableApi(url)) {
    if (request.headers.has('Authorization')) return;
    event.respondWith(networkFirst(request, DATA_CACHE, 4000));
    return;
  }

  // Any other API call (cart, orders, auth) must always see the server.
  if (url.pathname.startsWith('/api/')) return;

  // Hashed bundles, styles, fonts and images.
  if (url.origin === self.location.origin) {
    if (request.destination === 'image') {
      let finishBackground;
      const backgroundTask = new Promise((resolve) => { finishBackground = resolve; });
      event.waitUntil(backgroundTask);
      event.respondWith(cacheFirstImage(request, finishBackground));
      return;
    }
    event.respondWith(staleWhileRevalidate(request, STATIC_CACHE));
  }
});
