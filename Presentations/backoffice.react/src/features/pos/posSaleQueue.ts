export type PosSaleRequest = {
  shiftId: string;
  lines: Array<{ productId: string; quantity: number }>;
  payments: Array<{ method: string; amount: number }>;
};

export type QueuedPosSale = {
  id: string;
  createdAt: string;
  /** Missing on records created before queue ownership was introduced; those records fail closed. */
  operatorId?: string;
  request: PosSaleRequest;
};

const DATABASE = 'pos-queue';
const STORE = 'sales';

function openQueue(): Promise<IDBDatabase> {
  return new Promise((resolve, reject) => {
    const request = indexedDB.open(DATABASE, 1);
    request.onupgradeneeded = () => request.result.createObjectStore(STORE, { keyPath: 'id' });
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error ?? new Error('Could not open POS sale queue.'));
  });
}

async function withStore<T>(mode: IDBTransactionMode, action: (store: IDBObjectStore) => IDBRequest<T>): Promise<T> {
  const database = await openQueue();
  try {
    return await new Promise<T>((resolve, reject) => {
      const transaction = database.transaction(STORE, mode);
      const request = action(transaction.objectStore(STORE));
      request.onsuccess = () => resolve(request.result);
      request.onerror = () => reject(request.error ?? new Error('POS sale queue operation failed.'));
      transaction.onabort = () => reject(transaction.error ?? new Error('POS sale queue transaction aborted.'));
    });
  } finally {
    database.close();
  }
}

export function enqueuePosSale(sale: QueuedPosSale): Promise<IDBValidKey> {
  return withStore('readwrite', (store) => store.put(sale));
}

export function listQueuedPosSales(): Promise<QueuedPosSale[]> {
  return withStore('readonly', (store) => store.getAll());
}

export function removeQueuedPosSale(id: string): Promise<undefined> {
  return withStore('readwrite', (store) => store.delete(id));
}
