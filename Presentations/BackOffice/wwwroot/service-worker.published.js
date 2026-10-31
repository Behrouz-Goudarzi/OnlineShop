// Complete versioned WASM shell; no skipWaiting while an old tab is open.
self.importScripts('./service-worker-assets.js');
const prefix = 'storefront-admin-shell-';
const cacheName = prefix + self.assetsManifest.version;
const baseUrl = new URL('./', self.location.href);
const isCacheableAsset = asset => !/^service-worker(?:-assets)?\.js$/i.test(asset.url) && !/^web\.config$/i.test(asset.url);
const assetUrls = new Set(self.assetsManifest.assets.filter(isCacheableAsset).map(asset => new URL(asset.url, baseUrl).href));
self.addEventListener('install', event => event.waitUntil((async () => {
 const requests = self.assetsManifest.assets.filter(isCacheableAsset).map(asset => new Request(new URL(asset.url, baseUrl), { integrity: asset.hash, cache: 'no-cache' }));
 await (await caches.open(cacheName)).addAll(requests);
})()));
self.addEventListener('activate', event => event.waitUntil((async () => {
 const keys = await caches.keys();
 await Promise.all(keys.filter(key => key.startsWith(prefix) && key !== cacheName).map(key => caches.delete(key)));
})()));
self.addEventListener('fetch', event => {
 const request = event.request; const url = new URL(request.url);
 // Cache only build-manifest assets, never API or authenticated responses.
 if (request.method !== 'GET' || url.origin !== baseUrl.origin || request.headers.has('Authorization')) return;
 if (assetUrls.has(url.href)) { event.respondWith(caches.open(cacheName).then(async cache => (await cache.match(request)) || fetch(request))); return; }
 const relative = url.pathname.slice(baseUrl.pathname.length).replace(/\/$/, '');
 const isAdminRoute = /^(|products|categories|orders|customers|comments|content|accounting|inventory|reports|settings|components|not-found)$/.test(relative);
 if (request.mode === 'navigate' && url.pathname.startsWith(baseUrl.pathname) && isAdminRoute) {
  event.respondWith((async () => {
   const cache = await caches.open(cacheName);
   return (await cache.match(new URL('index.html', baseUrl))) || fetch(request).catch(async () => (await cache.match(new URL('offline.html', baseUrl))) || new Response('You are offline.', { status: 503 }));
  })());
 }
});

