export const PROMPT_DISMISS_DAYS = 7;
export const PROMPT_AUTO_DISMISS_MS = 8_000;
export const INSTALL_DISMISS_KEY = 'shop:install-dismissed-at';
export const UPDATE_DISMISS_KEY = 'shop:update-dismissed-at';

const cooldownMs = PROMPT_DISMISS_DAYS * 24 * 60 * 60 * 1_000;

export function wasPromptDismissedRecently(key: string, now = Date.now(), storage: Storage = window.localStorage): boolean {
  try {
    const timestamp = Number(storage.getItem(key));
    const age = now - timestamp;
    return Number.isFinite(timestamp) && age >= 0 && age < cooldownMs;
  } catch {
    return false;
  }
}

export function rememberPromptDismissal(key: string, storage: Storage = window.localStorage): void {
  try {
    storage.setItem(key, String(Date.now()));
  } catch {
    // Blocked storage only means a prompt may be offered again on the next visit.
  }
}
