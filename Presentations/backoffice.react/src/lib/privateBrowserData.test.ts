import { afterEach, describe, expect, it, vi } from 'vitest';
import { clearPrivateBrowserData } from './privateBrowserData';

describe('clearPrivateBrowserData', () => {
  const originalCacheDescriptor = Object.getOwnPropertyDescriptor(window, 'caches');
  const originalIndexedDbDescriptor = Object.getOwnPropertyDescriptor(window, 'indexedDB');
  afterEach(() => {
    vi.restoreAllMocks();
    if (originalCacheDescriptor) Object.defineProperty(window, 'caches', originalCacheDescriptor);
    else Reflect.deleteProperty(window, 'caches');
    if (originalIndexedDbDescriptor) Object.defineProperty(window, 'indexedDB', originalIndexedDbDescriptor);
  });

  it('clears browser caches and private databases while preserving the POS sale queue', async () => {
    const cacheDelete = vi.fn().mockResolvedValue(true);
    Object.defineProperty(window, 'caches', {
      configurable: true,
      value: { keys: vi.fn().mockResolvedValue(['private-api', 'workbox-precache']), delete: cacheDelete }
    });
    const firstDelete = { onsuccess: null as (() => void) | null, onerror: null as (() => void) | null, onblocked: null as (() => void) | null };
    const secondDelete = { ...firstDelete };
    const databaseFactory = {
      databases: vi.fn().mockResolvedValue([{ name: 'pos-queue' }, { name: 'admin-cache' }]),
      deleteDatabase: vi.fn((name: string) => {
      const request = name === 'pos-queue' ? firstDelete : secondDelete;
      queueMicrotask(() => request.onsuccess?.());
      return request as unknown as IDBOpenDBRequest;
      })
    };
    Object.defineProperty(window, 'indexedDB', { configurable: true, value: databaseFactory });

    await clearPrivateBrowserData();

    expect(cacheDelete).toHaveBeenCalledTimes(2);
    expect(databaseFactory.deleteDatabase).not.toHaveBeenCalledWith('pos-queue');
    expect(databaseFactory.deleteDatabase).toHaveBeenCalledWith('admin-cache');
  });
});
