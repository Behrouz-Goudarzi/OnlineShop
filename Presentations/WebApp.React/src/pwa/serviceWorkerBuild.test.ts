import 'fake-indexeddb/auto';
import { mkdir, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { runInNewContext } from 'node:vm';
import { MessageChannel as NodeMessageChannel } from 'node:worker_threads';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { createBuildRevision, renderBuildServiceWorker, renderVersionedServiceWorker } from '../../scripts/revision-sw.mjs';
import { observeRegistrationUpdates, readWorkerRevision } from './register';
import { enqueueCartAdd, listQueuedCartAdds } from './cartQueue';


async function deleteQueueDatabase(name: string): Promise<void> {
  await new Promise<void>((resolveDelete, reject) => {
    const request = indexedDB.deleteDatabase(name);
    request.onsuccess = () => resolveDelete();
    request.onerror = () => reject(request.error);
    request.onblocked = () => reject(new Error('Database delete blocked: ' + name));
  });
}

async function addLegacyQueueRecord(record: Record<string, unknown>): Promise<void> {
  const database = await new Promise<IDBDatabase>((resolveDatabase, reject) => {
    const request = indexedDB.open('onlineshop-private-browser-data', 1);
    request.onupgradeneeded = () => {
      if (!request.result.objectStoreNames.contains('pending-cart-adds')) {
        request.result.createObjectStore('pending-cart-adds', { keyPath: 'id' });
      }
    };
    request.onsuccess = () => resolveDatabase(request.result);
    request.onerror = () => reject(request.error);
  });
  try {
    await new Promise<void>((resolveWrite, reject) => {
      const transaction = database.transaction('pending-cart-adds', 'readwrite');
      transaction.objectStore('pending-cart-adds').put(record);
      transaction.oncomplete = () => resolveWrite();
      transaction.onerror = () => reject(transaction.error);
      transaction.onabort = () => reject(transaction.error);
    });
  } finally {
    database.close();
  }
}

async function createCandidate(indexHtml: string) {
  const distDirectory = await mkdtemp(join(tmpdir(), 'shop-sw-candidate-'));
  const source = await readFile(resolve(process.cwd(), 'public/sw.js'), 'utf8');
  await Promise.all([
    writeFile(join(distDirectory, 'index.html'), indexHtml),
    writeFile(join(distDirectory, 'manifest.webmanifest'), '{"name":"shop"}'),
    writeFile(join(distDirectory, 'sw.js'), source)
  ]);
  const revision = await createBuildRevision(distDirectory);
  const artifact = renderVersionedServiceWorker(source, revision);
  const listeners = new Map<string, (event: { data: unknown; ports: MessagePort[] }) => void>();
  const workerScope = {
    addEventListener: (type: string, listener: (event: { data: unknown; ports: MessagePort[] }) => void) => {
      listeners.set(type, listener);
    },
    location: { origin: 'https://shop.test' }
  };
  runInNewContext(artifact, { self: workerScope });
  const candidate = Object.assign(new EventTarget(), {
    state: 'installed' as ServiceWorkerState,
    postMessage: (data: unknown, transfer?: Transferable[]) => {
      listeners.get('message')?.({ data, ports: (transfer ?? []) as MessagePort[] });
    }
  }) as unknown as ServiceWorker;

  return { revision, candidate, distDirectory };
}

afterEach(() => {
  vi.unstubAllGlobals();
  vi.useRealTimers();
});

describe('storefront service worker build revision', () => {
  it('replaces the worker cache token with a stable build revision', async () => {
    const distDirectory = await mkdtemp(join(tmpdir(), 'shop-sw-build-'));
    try {
      await Promise.all([
        writeFile(join(distDirectory, 'index.html'), '<script src="/assets/app-a1.js"></script>'),
        writeFile(join(distDirectory, 'manifest.webmanifest'), '{"name":"shop"}'),
        writeFile(join(distDirectory, 'sw.js'), "const CACHE_REVISION = '__BUILD_REVISION__';")
      ]);
      const revision = await createBuildRevision(distDirectory);
      const worker = await readFile(resolve(process.cwd(), 'public/sw.js'), 'utf8');

      expect(revision).toMatch(/^[a-f0-9]{12}$/);
      const versionedWorker = renderVersionedServiceWorker(worker, revision);
      expect(versionedWorker).toContain(`const CACHE_REVISION = '${revision}'`);
      expect(versionedWorker).toContain('`shop-static-${CACHE_REVISION}`');
      expect(() => renderVersionedServiceWorker(worker, 'invalid')).toThrow(/12 lowercase hex/);
    } finally {
      await rm(distDirectory, { recursive: true, force: true });
    }
  });

  it('precaches built index JavaScript and CSS assets and rejects broken references', async () => {
    const distDirectory = await mkdtemp(join(tmpdir(), 'shop-sw-assets-'));
    const indexHtml = [
      '<script type="module" src="/assets/app-a1.js"></script>',
      '<link rel="modulepreload" href="/assets/vendor-a1.js">',
      '<link rel="stylesheet" href="/assets/app-a1.css">',
      '<link rel="canonical" href="https://shop.test/">'
    ].join('\n');
    const source = [
      "const CACHE_REVISION = '__BUILD_REVISION__';",
      "const PRECACHE = ['/', '/offline.html'];"
    ].join('\n');
    try {
      await mkdir(join(distDirectory, 'assets'), { recursive: true });
      await Promise.all([
        writeFile(join(distDirectory, 'index.html'), indexHtml),
        writeFile(join(distDirectory, 'manifest.webmanifest'), '{"name":"shop"}'),
        writeFile(join(distDirectory, 'offline.html'), '<!doctype html>'),
        writeFile(join(distDirectory, 'assets', 'app-a1.js'), 'app'),
        writeFile(join(distDirectory, 'assets', 'vendor-a1.js'), 'vendor'),
        writeFile(join(distDirectory, 'assets', 'app-a1.css'), 'body{}')
      ]);

      const generatedWorker = await renderBuildServiceWorker(source, indexHtml, distDirectory);
      expect(generatedWorker).toContain('"/assets/app-a1.js"');
      expect(generatedWorker).toContain('"/assets/vendor-a1.js"');
      expect(generatedWorker).toContain('"/assets/app-a1.css"');
      expect(generatedWorker).toContain('"/offline.html"');
      expect(generatedWorker).not.toContain('https://shop.test/');

      const revision = await createBuildRevision(distDirectory, generatedWorker);
      expect(renderVersionedServiceWorker(generatedWorker, revision)).toContain(`const CACHE_REVISION = '${revision}'`);

      await expect(renderBuildServiceWorker(source, '<script src="/assets/missing.js"></script>', distDirectory))
        .rejects.toThrow(/PRECACHE asset is missing from dist: \/assets\/missing\.js/);
    } finally {
      await rm(distDirectory, { recursive: true, force: true });
    }
  });

  it('reads revisions from waiting and newly installed candidate worker artifacts', async () => {
    vi.stubGlobal('MessageChannel', NodeMessageChannel);
    const candidateA = await createCandidate('<script src="/assets/app-a.js"></script>');
    const candidateB = await createCandidate('<script src="/assets/app-b.js"></script>');
    try {
      expect(candidateB.revision).not.toBe(candidateA.revision);
      expect(await readWorkerRevision(candidateA.candidate)).toBe(candidateA.revision);

      const waitingRegistration = Object.assign(new EventTarget(), {
        waiting: candidateA.candidate,
        installing: null
      }) as EventTarget & ServiceWorkerRegistration;
      const waitingRevision = new Promise<string | null>((resolveRevision) => {
        observeRegistrationUpdates(waitingRegistration, resolveRevision, () => true);
      });
      expect(await waitingRevision).toBe(candidateA.revision);

      const installingRegistration = Object.assign(new EventTarget(), {
        waiting: null,
        installing: candidateB.candidate
      }) as EventTarget & ServiceWorkerRegistration;
      const installedRevision = new Promise<string | null>((resolveRevision) => {
        observeRegistrationUpdates(installingRegistration, resolveRevision, () => true);
      });
      installingRegistration.dispatchEvent(new Event('updatefound'));
      candidateB.candidate.dispatchEvent(new Event('statechange'));
      expect(await installedRevision).toBe(candidateB.revision);
    } finally {
      await Promise.all([
        rm(candidateA.distDirectory, { recursive: true, force: true }),
        rm(candidateB.distDirectory, { recursive: true, force: true })
      ]);
    }
  });

  it('treats a worker that cannot report its revision as unknown', async () => {
    vi.useFakeTimers();
    vi.stubGlobal('MessageChannel', NodeMessageChannel);
    const oldWorker = { postMessage: vi.fn() } as unknown as ServiceWorker;
    const revision = readWorkerRevision(oldWorker);
    await vi.advanceTimersByTimeAsync(1_000);
    expect(await revision).toBeNull();
  });

  it('keeps cart, identity, order and payment endpoints out of every cache strategy', async () => {
    const worker = await readFile(resolve(process.cwd(), 'public/sw.js'), 'utf8');
    const networkOnlyGuard = worker.indexOf('if (url.pathname.startsWith(\'/api/\') && isNeverCacheApi(url)) return;');
    const publicApiCache = worker.indexOf('if (isCacheableApi(url)) {');

    expect(worker).toContain("/^\\/api\\/cart(?:\\/|$)/");
    expect(worker).toContain("/^\\/api\\/identity(?:\\/|$)/");
    expect(worker).toContain("/^\\/api\\/orders(?:\\/|$)/");
    expect(worker).toContain("/^\\/api\\/payments(?:\\/|$)/");
    expect(networkOnlyGuard).toBeGreaterThan(-1);
    expect(networkOnlyGuard).toBeLessThan(publicApiCache);
  });

  it('does not cache private account navigations or return a previous session offline', async () => {
    const listeners = new Map<string, (event: Record<string, unknown>) => void>();
    const cachedResponses = new Map<string, Response>();
    const pageCache = {
      match: vi.fn(async (request: Request) => cachedResponses.get(request.url) ?? null),
      put: vi.fn(async (request: Request, response: Response) => { cachedResponses.set(request.url, response.clone()); })
    };
    const cacheStorage = {
      open: vi.fn(async () => pageCache),
      match: vi.fn(async (request: string | Request) => cachedResponses.get(typeof request === 'string' ? new URL(request, 'https://shop.test').href : request.url) ?? null)
    };
    const localFetch = vi.fn()
      .mockResolvedValueOnce(new Response('private response from session A', { status: 200 }))
      .mockRejectedValueOnce(new TypeError('offline'))
      .mockResolvedValueOnce(new Response('private response from session A', { status: 200 }))
      .mockRejectedValueOnce(new TypeError('offline'))
      .mockResolvedValueOnce(new Response('private response from session A', { status: 200 }))
      .mockRejectedValueOnce(new TypeError('offline'));
    const workerScope = {
      addEventListener: (type: string, listener: (event: Record<string, unknown>) => void) => listeners.set(type, listener),
      location: { origin: 'https://shop.test' }
    };
    const worker = await readFile(resolve(process.cwd(), 'public/sw.js'), 'utf8');
    runInNewContext(worker, { self: workerScope, caches: cacheStorage, fetch: localFetch, URL, Response });
    const fetchListener = listeners.get('fetch');
    if (!fetchListener) throw new Error('Worker did not register a fetch listener');

    const dispatchNavigation = async (path: string) => {
      let responsePromise: Promise<Response> | undefined;
      fetchListener({
        request: { method: 'GET', url: `https://shop.test${path}`, mode: 'navigate', headers: new Headers() },
        preloadResponse: Promise.resolve(null),
        respondWith: (response: Promise<Response>) => { responsePromise = response; }
      });
      if (!responsePromise) throw new Error(`Worker did not intercept private navigation ${path}`);
      return responsePromise;
    };

    for (const path of ['/account', '/orders/123', '/wishlist']) {
      const onlineResponse = await dispatchNavigation(path);
      expect(await onlineResponse.text()).toBe('private response from session A');
      expect(pageCache.put).not.toHaveBeenCalled();

      const offlineResponse = await dispatchNavigation(path);
      expect(offlineResponse.status).toBe(503);
      expect(offlineResponse.headers.get('Cache-Control')).toMatch(/no-store/i);
      expect(await offlineResponse.text()).not.toContain('session A');
      expect(pageCache.match).not.toHaveBeenCalled();
    }

    for (const callIndex of [1, 3, 5]) {
      expect(localFetch).toHaveBeenNthCalledWith(
        callIndex,
        expect.objectContaining({ url: expect.stringMatching(/^https:\/\/shop\.test\//) }),
        { cache: 'no-store' }
      );
    }
    expect(cacheStorage.open).not.toHaveBeenCalled();
    expect(cacheStorage.match).not.toHaveBeenCalled();
    expect(cachedResponses.size).toBe(0);
  });

  it('replays queued cart additions through Background Sync with the same client key', async () => {
    const worker = await readFile(resolve(process.cwd(), 'public/sw.js'), 'utf8');

    expect(worker).toContain("self.addEventListener('sync'");
    expect(worker).toContain("event.tag === 'shop-cart-adds'");
    expect(worker).toContain("'Idempotency-Key': item.id");
    expect(worker).toContain("event.data.type === 'SYNC_CART_ADDS'");
    expect(worker).toContain('syncedCartIds: [...syncedCartIds]');
    expect(worker).toContain('rejectedCartIds: [...rejectedCartIds]');
    expect(worker).toContain('syncedCartIds.add(item.cartId)');
    expect(worker).toContain('rejectedCartIds.add(item.cartId)');
  });

  it('keeps account and legacy rows out of worker transport while syncing explicit guest adds', async () => {
    const legacyDatabase = 'onlineshop-private-browser-data';
    const accountDatabase = 'onlineshop-account-cart-data';
    await Promise.all([deleteQueueDatabase(legacyDatabase), deleteQueueDatabase(accountDatabase)]);
    try {
      await enqueueCartAdd({ id: 'operation-A', cartId: 'shared-cart', productId: 'product-A', quantity: 1, owner: { kind: 'account', userId: 'account-A' } });
      await enqueueCartAdd({ id: 'operation-B', cartId: 'shared-cart', productId: 'product-B', quantity: 1, owner: { kind: 'account', userId: 'account-B' } } as never);
      await enqueueCartAdd({ id: 'operation-guest', cartId: 'guest-cart', productId: 'product-guest', quantity: 1, owner: { kind: 'guest' } } as never);
      await addLegacyQueueRecord({ id: 'legacy-ownerless', cartId: 'old-cart', productId: 'old-product', quantity: 1, apiBaseUrl: 'https://api.test', addedAt: 0 });

      const listeners = new Map<string, (event: { tag: string; waitUntil: (promise: Promise<unknown>) => void }) => void>();
      const localFetch = vi.fn().mockResolvedValue({ ok: true, status: 200 });
      const workerScope = {
        addEventListener: (type: string, listener: (event: { tag: string; waitUntil: (promise: Promise<unknown>) => void }) => void) => listeners.set(type, listener),
        clients: { matchAll: vi.fn().mockResolvedValue([]) },
        location: { origin: 'https://shop.test' }
      };
      const worker = await readFile(resolve(process.cwd(), 'public/sw.js'), 'utf8');
      runInNewContext(worker, { self: workerScope, indexedDB, fetch: localFetch, URL });
      let syncCompletion: Promise<unknown> | undefined;
      listeners.get('sync')?.({ tag: 'shop-cart-adds', waitUntil: (promise) => { syncCompletion = promise; } });
      if (!syncCompletion) throw new Error('Worker did not start the cart sync event');
      await syncCompletion;

      expect(localFetch).toHaveBeenCalledOnce();
      expect(localFetch.mock.calls[0]?.[1]?.headers['Idempotency-Key']).toBe('operation-guest');
      expect((await listQueuedCartAdds()).map((item) => item.id).sort()).toEqual([
        'legacy-ownerless', 'operation-A', 'operation-B'
      ]);
    } finally {
      await Promise.all([deleteQueueDatabase(legacyDatabase), deleteQueueDatabase(accountDatabase)]);
    }
  });

  it('uses a separate size-limited LRU cache for same-origin product images', async () => {
    const worker = await readFile(resolve(process.cwd(), 'public/sw.js'), 'utf8');

    expect(worker).toContain('const IMAGE_CACHE_MAX_ENTRIES = 100;');
    expect(worker).toContain('const IMAGE_CACHE_MAX_BYTES = 25 * 1024 * 1024;');
    expect(worker).toContain("request.destination === 'image'");
    expect(worker).toMatch(/cache\.delete\(request\)[\s\S]*?cache\.put\(request, cached\.clone\(\)\)/);
    expect(worker).toContain('then(() => trimImageCache(cache))');
    expect(worker).toContain("response.headers.get('Cache-Control')");
    expect(worker).toContain('event.waitUntil(backgroundTask)');
  });

  it('evicts least-recently-used images when the entry or byte budget is exceeded', async () => {
    const worker = await readFile(resolve(process.cwd(), 'public/sw.js'), 'utf8');
    const createHarness = (incomingSize: number) => {
      const entries = new Map<string, { request: { url: string }; response: Response }>();
      const cache = {
        keys: vi.fn(async () => [...entries.values()].map(({ request }) => request)),
        match: vi.fn(async (request: { url: string }) => entries.get(request.url)?.response.clone() ?? null),
        put: vi.fn(async (request: { url: string }, response: Response) => {
          entries.set(request.url, { request, response: response.clone() });
        }),
        delete: vi.fn(async (request: { url: string }) => entries.delete(request.url))
      };
      const listeners = new Map<string, (event: Record<string, unknown>) => void>();
      const fetchImage = vi.fn(async () => new Response('image', {
        status: 200,
        headers: { 'Content-Length': String(incomingSize) }
      }));
      const workerScope = {
        addEventListener: (type: string, listener: (event: Record<string, unknown>) => void) => listeners.set(type, listener),
        location: { origin: 'https://shop.test' }
      };
      runInNewContext(worker, {
        self: workerScope,
        caches: { open: vi.fn(async () => cache) },
        fetch: fetchImage,
        URL,
        Response,
        Headers
      });

      const dispatchImage = async (path: string) => {
        let responsePromise: Promise<Response> | undefined;
        let backgroundTask: Promise<unknown> | undefined;
        listeners.get('fetch')?.({
          request: { method: 'GET', url: `https://shop.test${path}`, destination: 'image', headers: new Headers() },
          respondWith: (response: Promise<Response>) => { responsePromise = response; },
          waitUntil: (task: Promise<unknown>) => { backgroundTask = task; }
        });
        if (!responsePromise || !backgroundTask) throw new Error('Worker did not intercept the image request');
        const response = await responsePromise;
        await backgroundTask;
        return response;
      };

      const seed = (path: string, size: number) => {
        const request = { url: `https://shop.test${path}` };
        entries.set(request.url, {
          request,
          response: new Response('cached image', { headers: { 'X-Shop-Cache-Size': String(size) } })
        });
      };

      return { cache, entries, dispatchImage, fetchImage, seed };
    };

    const countLimited = createHarness(1);
    for (let index = 0; index < 100; index++) {
      countLimited.seed(`/images/${String(index).padStart(3, '0')}.jpg`, 1);
    }
    await countLimited.dispatchImage('/images/000.jpg');
    await countLimited.dispatchImage('/images/new.jpg');
    expect(countLimited.entries.size).toBe(100);
    expect(countLimited.entries.has('https://shop.test/images/000.jpg')).toBe(true);
    expect(countLimited.entries.has('https://shop.test/images/001.jpg')).toBe(false);
    expect(countLimited.entries.has('https://shop.test/images/new.jpg')).toBe(true);

    const megabyte = 1024 * 1024;
    const byteLimited = createHarness(11 * megabyte);
    byteLimited.seed('/images/older-large.jpg', 15 * megabyte);
    await byteLimited.dispatchImage('/images/new-large.jpg');
    expect(byteLimited.entries.has('https://shop.test/images/older-large.jpg')).toBe(false);
    expect(byteLimited.entries.has('https://shop.test/images/new-large.jpg')).toBe(true);

    const oversized = createHarness(26 * megabyte);
    const oversizedResponse = await oversized.dispatchImage('/images/too-large.jpg');
    expect(oversizedResponse.status).toBe(200);
    expect(oversized.entries.size).toBe(0);
  });
});
