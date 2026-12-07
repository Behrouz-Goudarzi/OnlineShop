import { API_BASE_URL } from '../api/config';

const DATABASE = 'onlineshop-private-browser-data';
const STORE = 'pending-cart-adds';
const ACCOUNT_DATABASE = 'onlineshop-account-cart-data';
const ACCOUNT_STORE = 'pending-account-cart-adds';
const VERSION = 1;

export type CartQueueOwner =
  | { kind: 'guest' }
  | { kind: 'account'; userId: string }
  | { kind: 'unassigned' };

export interface QueuedCartAdd {
  id: string;
  cartId: string;
  productId: string;
  quantity: number;
  apiBaseUrl: string;
  addedAt: number;
  owner?: CartQueueOwner;
  failure?: 'rejected' | 'invalid';
}

type NewQueuedCartAdd = Omit<QueuedCartAdd, 'apiBaseUrl' | 'addedAt' | 'owner' | 'failure'> & { owner: CartQueueOwner };

function openDatabase(databaseName = DATABASE, storeName = STORE): Promise<IDBDatabase> {
  return new Promise((resolve, reject) => {
    const request = indexedDB.open(databaseName, VERSION);
    request.onupgradeneeded = () => {
      const database = request.result;
      if (!database.objectStoreNames.contains(storeName)) database.createObjectStore(storeName, { keyPath: 'id' });
    };
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error ?? new Error('Could not open offline cart storage.'));
  });
}

async function withQueueDatabases<T>(operation: (guestDatabase: IDBDatabase, accountDatabase: IDBDatabase) => Promise<T>): Promise<T> {
  const databases: IDBDatabase[] = [];
  try {
    const guestDatabase = await openDatabase();
    databases.push(guestDatabase);
    const accountDatabase = await openDatabase(ACCOUNT_DATABASE, ACCOUNT_STORE);
    databases.push(accountDatabase);
    return await operation(guestDatabase, accountDatabase);
  } finally {
    databases.forEach((database) => database.close());
  }
}

function readStore(database: IDBDatabase, storeName: string): Promise<QueuedCartAdd[]> {
  return new Promise((resolve, reject) => {
    const request = database.transaction(storeName, 'readonly').objectStore(storeName).getAll();
    request.onsuccess = () => resolve((request.result as unknown[])
      .map((item) => hasReplayableCartAddShape(item) ? item : markQueueItemForReview(item))
      .sort((left, right) => left.addedAt - right.addedAt));
    request.onerror = () => reject(request.error ?? new Error('Could not read queued cart updates.'));
  });
}

function isCartQueueOwner(owner: unknown): owner is CartQueueOwner | undefined {
  if (owner === undefined) return true;
  if (!owner || typeof owner !== 'object') return false;
  const candidate = owner as Partial<CartQueueOwner>;
  return candidate.kind === 'guest'
    || candidate.kind === 'unassigned'
    || (candidate.kind === 'account' && typeof candidate.userId === 'string');
}

function markQueueItemForReview(item: unknown): QueuedCartAdd {
  const row = item && typeof item === 'object' ? { ...(item as Record<string, unknown>) } : {};
  if (!isCartQueueOwner(row.owner)) delete row.owner;
  return { ...row, failure: 'invalid' } as unknown as QueuedCartAdd;
}

function hasReplayableCartAddShape(item: unknown): item is QueuedCartAdd {
  if (!item || typeof item !== 'object') return false;
  const candidate = item as Partial<QueuedCartAdd>;
  return typeof candidate.id === 'string'
    && typeof candidate.cartId === 'string'
    && typeof candidate.productId === 'string'
    && typeof candidate.quantity === 'number'
    && typeof candidate.apiBaseUrl === 'string'
    && typeof candidate.addedAt === 'number'
    && isCartQueueOwner(candidate.owner);
}

function waitForTransaction(transaction: IDBTransaction, failureMessage: string): Promise<void> {
  return new Promise((resolve, reject) => {
    transaction.oncomplete = () => resolve();
    transaction.onerror = () => reject(transaction.error ?? new Error(failureMessage));
    transaction.onabort = () => reject(transaction.error ?? new Error(failureMessage));
  });
}

export async function enqueueCartAdd(item: NewQueuedCartAdd): Promise<number> {
  const isGuest = item.owner.kind === 'guest';
  const database = isGuest ? await openDatabase() : await openDatabase(ACCOUNT_DATABASE, ACCOUNT_STORE);
  try {
    const storeName = isGuest ? STORE : ACCOUNT_STORE;
    const transaction = database.transaction(storeName, 'readwrite');
    transaction.objectStore(storeName).put({ ...item, apiBaseUrl: API_BASE_URL, addedAt: Date.now() } satisfies QueuedCartAdd);
    await waitForTransaction(transaction, 'Could not queue the cart update.');
  } finally {
    database.close();
  }
  return countQueuedCartAdds();
}

export async function listQueuedCartAdds(): Promise<QueuedCartAdd[]> {
  return withQueueDatabases(async (guestDatabase, accountDatabase) => {
    const [guestAdds, accountAdds] = await Promise.all([
      readStore(guestDatabase, STORE),
      readStore(accountDatabase, ACCOUNT_STORE)
    ]);
    return [...guestAdds, ...accountAdds].sort((left, right) => left.addedAt - right.addedAt);
  });
}

function ownersMatch(left: CartQueueOwner | undefined, right: CartQueueOwner): boolean {
  if (!left || left.kind !== right.kind) return false;
  return left.kind !== 'account' || (right.kind === 'account' && left.userId === right.userId);
}

export async function countQueuedCartAdds(cartId?: string, owner?: CartQueueOwner): Promise<number> {
  const items = await listQueuedCartAdds();
  return items.filter((item) => (!cartId || item.cartId === cartId) && (!owner || ownersMatch(item.owner, owner))).length;
}

async function deleteFromStore(database: IDBDatabase, storeName: string, id: string): Promise<void> {
  const transaction = database.transaction(storeName, 'readwrite');
  transaction.objectStore(storeName).delete(id);
  await waitForTransaction(transaction, 'Could not update queued cart data.');
}

export async function removeQueuedCartAdd(id: string): Promise<void> {
  await withQueueDatabases(async (guestDatabase, accountDatabase) => {
    await Promise.all([
      deleteFromStore(guestDatabase, STORE, id),
      deleteFromStore(accountDatabase, ACCOUNT_STORE, id)
    ]);
  });
}

async function markRejectedInStore(database: IDBDatabase, storeName: string, id: string): Promise<void> {
  const transaction = database.transaction(storeName, 'readwrite');
  const store = transaction.objectStore(storeName);
  const request = store.get(id);
  request.onsuccess = () => {
    if (request.result) store.put({ ...request.result, failure: 'rejected' } satisfies QueuedCartAdd);
  };
  await waitForTransaction(transaction, 'Could not record the cart update status.');
}

export async function markQueuedCartAddRejected(id: string): Promise<void> {
  await withQueueDatabases(async (guestDatabase, accountDatabase) => {
    await Promise.all([
      markRejectedInStore(guestDatabase, STORE, id),
      markRejectedInStore(accountDatabase, ACCOUNT_STORE, id)
    ]);
  });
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
