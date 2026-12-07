import { mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { runInNewContext } from 'node:vm';
import { MessageChannel as NodeMessageChannel } from 'node:worker_threads';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { createBuildRevision, renderVersionedServiceWorker } from '../../scripts/revision-sw.mjs';
import { observeRegistrationUpdates, readWorkerRevision } from './register';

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
});
