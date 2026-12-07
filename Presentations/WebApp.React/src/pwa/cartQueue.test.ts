import 'fake-indexeddb/auto';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { countQueuedCartAdds, enqueueCartAdd, listQueuedCartAdds, markQueuedCartAddRejected, removeQueuedCartAdd } from './cartQueue';

const databaseNames = ['onlineshop-private-browser-data', 'onlineshop-account-cart-data'];

function deleteQueueDatabase(): Promise<void> {
  return Promise.all(databaseNames.map((name) => new Promise<void>((resolve, reject) => {
    const request = indexedDB.deleteDatabase(name);
    request.onsuccess = () => resolve();
    request.onerror = () => reject(request.error);
    request.onblocked = () => reject(new Error('Queue database remained open during test cleanup.'));
  }))).then(() => undefined);
}

describe('offline cart queue storage', () => {
  beforeEach(deleteQueueDatabase);
  afterEach(deleteQueueDatabase);

  it('persists one client-keyed add, exposes its pending status and removes it after sync', async () => {
    const operation = { id: crypto.randomUUID(), cartId: crypto.randomUUID(), productId: crypto.randomUUID(), quantity: 2, owner: { kind: 'account' as const, userId: 'account-A' } };

    expect(await enqueueCartAdd(operation)).toBe(1);
    expect(await listQueuedCartAdds()).toEqual([expect.objectContaining(operation)]);
    expect((await listQueuedCartAdds())[0]?.apiBaseUrl).toMatch(/^https?:\/\//);

    await markQueuedCartAddRejected(operation.id);
    expect((await listQueuedCartAdds())[0]?.failure).toBe('rejected');
    await removeQueuedCartAdd(operation.id);
    expect(await countQueuedCartAdds()).toBe(0);
  });

  it('counts pending writes only for the requested cart when presenting a cart-specific status', async () => {
    await enqueueCartAdd({ id: 'operation-X', cartId: 'cart-X', productId: 'product-X', quantity: 1, owner: { kind: 'account', userId: 'account-X' } });
    await enqueueCartAdd({ id: 'operation-Y', cartId: 'cart-Y', productId: 'product-Y', quantity: 2, owner: { kind: 'guest' } });
    await markQueuedCartAddRejected('operation-X');

    expect(await countQueuedCartAdds('cart-X')).toBe(1);
    expect(await countQueuedCartAdds('cart-Y')).toBe(1);
    expect(await countQueuedCartAdds('cart-Z')).toBe(0);
    expect(await countQueuedCartAdds()).toBe(2);
    expect((await listQueuedCartAdds()).map((item) => item.id).sort()).toEqual(['operation-X', 'operation-Y']);
  });
});
