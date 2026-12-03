import { mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import { createBuildRevision, renderVersionedServiceWorker } from '../../scripts/revision-sw.mjs';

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
