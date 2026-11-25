const STORAGE_KEY = 'onlineshop.session';

export interface PersistedSession {
  refreshToken: string;
  expiresAt: string | null;
}

/**
 * Only the refresh token is persisted. The access token stays in memory, so a reload
 * exchanges the refresh token for a fresh short-lived access token.
 */
export function readSession(): PersistedSession | null {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as PersistedSession;
    return parsed.refreshToken ? parsed : null;
  } catch {
    return null;
  }
}

export function writeSession(session: PersistedSession | null): void {
  try {
    if (!session) window.localStorage.removeItem(STORAGE_KEY);
    else window.localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  } catch {
    // Storage can be blocked; the session then lives for this tab only.
  }
}
