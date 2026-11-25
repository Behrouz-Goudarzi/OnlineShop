const STORAGE_KEY = 'onlineshop.cart.id';

let cached: string | null = null;

/** Stable anonymous cart identity, kept per browser so a reload does not lose the basket. */
export function getCartId(): string {
  if (cached) return cached;
  try {
    const stored = window.localStorage.getItem(STORAGE_KEY);
    if (stored) {
      cached = stored;
      return stored;
    }
  } catch {
    // Storage can be blocked; fall through to an in-memory id.
  }
  const created = crypto.randomUUID();
  try {
    window.localStorage.setItem(STORAGE_KEY, created);
  } catch {
    // Best effort only.
  }
  cached = created;
  return created;
}
