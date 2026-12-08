export async function clearPrivateBrowserData(): Promise<void> {
  if (typeof window === 'undefined') return;

  if ('caches' in window) {
    const cacheNames = await window.caches.keys();
    await Promise.all(cacheNames.map((name) => window.caches.delete(name)));
  }

  const databaseFactory = window.indexedDB as IDBFactory & {
    databases?: () => Promise<Array<{ name?: string }>>;
  };
  if (!databaseFactory.databases) return;

  const databases = await databaseFactory.databases();
  await Promise.all(databases.flatMap(({ name }) => name && name !== 'pos-queue' ? [new Promise<void>((resolve) => {
    const request = window.indexedDB.deleteDatabase(name);
    request.onsuccess = () => resolve();
    request.onerror = () => resolve();
    request.onblocked = () => resolve();
  })] : []));
}
