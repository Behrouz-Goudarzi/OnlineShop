import { describe, expect, it } from 'vitest';
import { INSTALL_DISMISS_KEY, PROMPT_AUTO_DISMISS_MS, UPDATE_DISMISS_KEY, wasPromptDismissedRecently } from './promptPreferences';

function memoryStorage(value: string | null): Storage {
  return {
    getItem: () => value,
    setItem: () => undefined,
    removeItem: () => undefined,
    clear: () => undefined,
    key: () => null,
    get length() { return value === null ? 0 : 1; }
  };
}

describe('PWA prompt dismissal preferences', () => {
  it('uses separate cooldown keys for install and update prompts', () => {
    expect(INSTALL_DISMISS_KEY).not.toBe(UPDATE_DISMISS_KEY);
    expect(PROMPT_AUTO_DISMISS_MS).toBe(8_000);
  });

  it('suppresses a prompt for seven days and permits it after the cooldown', () => {
    const now = 1_800_000_000_000;
    const timestamp = now - 24 * 60 * 60 * 1_000;
    expect(wasPromptDismissedRecently(INSTALL_DISMISS_KEY, now, memoryStorage(String(timestamp)))).toBe(true);
    expect(wasPromptDismissedRecently(INSTALL_DISMISS_KEY, timestamp + 7 * 24 * 60 * 60 * 1_000, memoryStorage(String(timestamp)))).toBe(false);
  });

  it('ignores invalid or future dismissal timestamps', () => {
    const now = 1_800_000_000_000;
    expect(wasPromptDismissedRecently(INSTALL_DISMISS_KEY, now, memoryStorage('invalid'))).toBe(false);
    expect(wasPromptDismissedRecently(INSTALL_DISMISS_KEY, now, memoryStorage(String(now + 1)))).toBe(false);
  });
});
