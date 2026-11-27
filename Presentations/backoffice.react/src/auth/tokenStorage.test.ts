import { describe, expect, it } from 'vitest';
import { readSession, SESSION_STORAGE_KEY, writeSession } from './tokenStorage';

describe('token storage', () => {
  it('persists only the refresh token and expiry', () => {
    writeSession({ refreshToken: 'r'.repeat(48), expiresAt: '2027-01-01T00:00:00Z' });

    expect(readSession()).toEqual({
      refreshToken: 'r'.repeat(48),
      expiresAt: '2027-01-01T00:00:00Z'
    });
    expect(window.localStorage.getItem(SESSION_STORAGE_KEY)).not.toContain('accessToken');
  });

  it('removes malformed or short sessions', () => {
    window.localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify({ refreshToken: 'short' }));
    expect(readSession()).toBeNull();
    expect(window.localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('clears the persisted session', () => {
    writeSession({ refreshToken: 'r'.repeat(48), expiresAt: null });
    writeSession(null);
    expect(readSession()).toBeNull();
  });
});
