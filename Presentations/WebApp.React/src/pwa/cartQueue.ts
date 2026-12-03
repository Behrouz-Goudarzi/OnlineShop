import { API_BASE_URL } from '../api/config';

const DATABASE = 'onlineshop-private-browser-data';
const STORE = 'pending-cart-adds';
const VERSION = 1;

export interface QueuedCartAdd {
  id: string;
  cartId: string;
  productId: string;
  quantity: number;
  apiBaseUrl: string;
  addedAt: number;
  failure?: 'rejected';
}

function openDatabase(): Promise<IDBDatabase> {
  return new Promise((resolve, reject) => {
    const request = indexedDB.open(DATABASE, VERSION);
    request.onupgradeneeded = () => {
      const database = request.result;
      if (!database.objectStoreNames.contains(STORE)) database.createObjectStore(STORE, { keyPath: 'id' });
    };
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error ?? new Error('Could not open offline cart storage.'));
  });
}

export async function enqueueCartAdd(item: Omit<QueuedCartAdd, 'apiBaseUrl' | 'addedAt'>): Promise<number> {
  const database = await openDatabase();
  try {
    const transaction = database.transaction(STORE, 'readwrite');
    transaction.objectStore(STORE).put({ ...item, apiBaseUrl: API_BASE_URL, addedAt: Date.now() } satisfies QueuedCartAdd);
    await new Promise<void>((resolve, reject) => {
      transaction.oncomplete = () => resolve();
      transaction.onerror = () => reject(transaction.error ?? new Error('Could not queue the cart update.'));
      transaction.onabort = () => reject(transaction.error ?? new Error('Could not queue the cart update.'));
    });
  } finally {
    database.close();
  }
  return countQueuedCartAdds();
}

export async function listQueuedCartAdds(): Promise<QueuedCartAdd[]> {
  const database = await openDatabase();
  try {
    const items = await new Promise<QueuedCartAdd[]>((resolve, reject) => {
      const request = database.transaction(STORE, 'readonly').objectStore(STORE).getAll();
      request.onsuccess = () => resolve((request.result as QueuedCartAdd[]).sort((left, right) => left.addedAt - right.addedAt));
      request.onerror = () => reject(request.error ?? new Error('Could not read queued cart updates.'));
    });
    return items;
  } finally {
    database.close();
  }
}

export async function countQueuedCartAdds(cartId?: string): Promise<number> {
  const database = await openDatabase();
  try {
    return await new Promise<number>((resolve, reject) => {
      const store = database.transaction(STORE, 'readonly').objectStore(STORE);
      const request = cartId ? store.getAll() : store.count();
      request.onsuccess = () => resolve(cartId
        ? (request.result as QueuedCartAdd[]).filter((item) => item.cartId === cartId).length
        : request.result as number);
      request.onerror = () => reject(request.error ?? new Error('Could not count queued cart updates.'));
    });
  } finally {
    database.close();
  }
}

export async function removeQueuedCartAdd(id: string): Promise<void> {
  const database = await openDatabase();
  try {
    const transaction = database.transaction(STORE, 'readwrite');
    transaction.objectStore(STORE).delete(id);
    await new Promise<void>((resolve, reject) => {
      transaction.oncomplete = () => resolve();
      transaction.onerror = () => reject(transaction.error ?? new Error('Could not update queued cart data.'));
      transaction.onabort = () => reject(transaction.error ?? new Error('Could not update queued cart data.'));
    });
  } finally {
    database.close();
  }
}

export async function markQueuedCartAddRejected(id: string): Promise<void> {
  const database = await openDatabase();
  try {
    const transaction = database.transaction(STORE, 'readwrite');
    const store = transaction.objectStore(STORE);
    const request = store.get(id);
    request.onsuccess = () => {
      if (request.result) store.put({ ...request.result, failure: 'rejected' } satisfies QueuedCartAdd);
    };
    await new Promise<void>((resolve, reject) => {
      transaction.oncomplete = () => resolve();
      transaction.onerror = () => reject(transaction.error ?? new Error('Could not record the cart update status.'));
      transaction.onabort = () => reject(transaction.error ?? new Error('Could not record the cart update status.'));
    });
  } finally {
    database.close();
  }
}

export async function requestCartQueueSync(): Promise<boolean> {
  if (!('serviceWorker' in navigator)) return false;
  try {
    const registration = await navigator.serviceWorker.getRegistration() as (ServiceWorkerRegistration & { sync?: { register: (tag: string) => Promise<void> } }) | undefined;
    if (!registration?.active) return false;
    if (registration.sync) await registration.sync.register('shop-cart-adds');
    else registration.active.postMessage({ type: 'SYNC_CART_ADDS' });
    return true;
  } catch {
    return false;
  }
}
