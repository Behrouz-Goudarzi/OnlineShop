import 'fake-indexeddb/auto';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { countQueuedCartAdds, enqueueCartAdd, listQueuedCartAdds, markQueuedCartAddRejected, removeQueuedCartAdd } from './cartQueue';

const databaseName = 'onlineshop-private-browser-data';

function deleteQueueDatabase(): Promise<void> {
  return new Promise((resolve, reject) => {
    const request = indexedDB.deleteDatabase(databaseName);
    request.onsuccess = () => resolve();
    request.onerror = () => reject(request.error);
    request.onblocked = () => reject(new Error('Queue database remained open during test cleanup.'));
  });
}

describe('offline cart queue storage', () => {
  beforeEach(deleteQueueDatabase);
  afterEach(deleteQueueDatabase);

  it('persists one client-keyed add, exposes its pending status and removes it after sync', async () => {
    const operation = { id: crypto.randomUUID(), cartId: crypto.randomUUID(), productId: crypto.randomUUID(), quantity: 2 };

    expect(await enqueueCartAdd(operation)).toBe(1);
    expect(await listQueuedCartAdds()).toEqual([expect.objectContaining(operation)]);
    expect((await listQueuedCartAdds())[0]?.apiBaseUrl).toMatch(/^https?:\/\//);

    await markQueuedCartAddRejected(operation.id);
    expect((await listQueuedCartAdds())[0]?.failure).toBe('rejected');
    await removeQueuedCartAdd(operation.id);
    expect(await countQueuedCartAdds()).toBe(0);
  });
});
