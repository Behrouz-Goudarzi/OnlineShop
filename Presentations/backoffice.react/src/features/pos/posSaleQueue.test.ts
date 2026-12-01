import { indexedDB } from 'fake-indexeddb';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { enqueuePosSale, listQueuedPosSales, removeQueuedPosSale } from './posSaleQueue';

describe('POS offline sale queue', () => {
  beforeEach(() => {
    vi.stubGlobal('indexedDB', indexedDB);
  });

  afterEach(async () => {
    await new Promise<void>((resolve) => {
      const request = indexedDB.deleteDatabase('pos-queue');
      request.onsuccess = () => resolve();
      request.onerror = () => resolve();
      request.onblocked = () => resolve();
    });
    vi.unstubAllGlobals();
  });

  it('stores a sale with its stable idempotency key and removes it only after replay', async () => {
    const queued = {
      id: 'client-sale-key', createdAt: '2026-12-01T10:00:00.000Z',
      request: { shiftId: 'shift-1', lines: [{ productId: 'product-1', quantity: 2 }], payments: [{ method: 'Cash', amount: 100 }] }
    };

    await enqueuePosSale(queued);
    await expect(listQueuedPosSales()).resolves.toEqual([queued]);
    await removeQueuedPosSale(queued.id);
    await expect(listQueuedPosSales()).resolves.toEqual([]);
  });
});
