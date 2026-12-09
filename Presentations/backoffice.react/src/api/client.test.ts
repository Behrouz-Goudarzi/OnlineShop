import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { configureApiSession, get } from './client';

function jsonResponse(status: number, body: unknown): Response {
  return {
    status,
    ok: status >= 200 && status < 300,
    text: async () => JSON.stringify(body)
  } as Response;
}

describe('API client', () => {
  beforeEach(() => {
    configureApiSession({
      getAccessToken: () => 'old-token',
      refresh: async () => null,
      onSessionExpired: () => undefined
    });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('prefers problem detail and reads validation errors', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(422, {
      detail: 'یکی از مقادیر معتبر نیست.',
      errors: { Name: ['نام الزامی است.'] }
    })));

    await expect(get('/api/test', { auth: true })).rejects.toMatchObject({
      status: 422,
      message: 'یکی از مقادیر معتبر نیست.'
    });
  });

  it('refreshes once for parallel 401 responses and retries with the new token', async () => {
    let token = 'old-token';
    const refresh = vi.fn(async () => {
      token = 'fresh-token';
      return token;
    });
    const expired = vi.fn();
    configureApiSession({ getAccessToken: () => token, refresh, onSessionExpired: expired });

    let requestCount = 0;
    const fetchMock = vi.fn(async (_url: string, init?: RequestInit) => {
      requestCount += 1;
      if (requestCount <= 2) return jsonResponse(401, { detail: 'expired' });
      const headers = init?.headers as Record<string, string>;
      return jsonResponse(200, { authorization: headers.Authorization });
    });
    vi.stubGlobal('fetch', fetchMock);

    const [first, second] = await Promise.all([
      get<{ authorization: string }>('/api/test', { auth: true }),
      get<{ authorization: string }>('/api/test', { auth: true })
    ]);

    expect(refresh).toHaveBeenCalledTimes(1);
    expect(first.authorization).toBe('Bearer fresh-token');
    expect(second.authorization).toBe('Bearer fresh-token');
    expect(expired).not.toHaveBeenCalled();
  });

  it('clears the session when refresh fails', async () => {
    const expired = vi.fn();
    configureApiSession({
      getAccessToken: () => 'old-token',
      refresh: async () => null,
      onSessionExpired: expired
    });
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(401, { detail: 'expired' })));

    await expect(get('/api/test', { auth: true })).rejects.toMatchObject({ status: 401 });
    expect(expired).toHaveBeenCalledTimes(1);
  });

  it('surfaces role revocation as 403 without refreshing or clearing the session', async () => {
    const refresh = vi.fn(async () => 'unexpected-token');
    const expired = vi.fn();
    configureApiSession({
      getAccessToken: () => 'current-token',
      refresh,
      onSessionExpired: expired
    });
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(403, { detail: 'access denied' })));

    await expect(get('/api/admin/reports/dashboard', { auth: true })).rejects.toMatchObject({
      status: 403,
      message: 'access denied'
    });
    expect(refresh).not.toHaveBeenCalled();
    expect(expired).not.toHaveBeenCalled();
  });

  it('turns a transport failure into a Persian API error', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => { throw new TypeError('Failed to fetch'); }));

    await expect(get('/api/test', { auth: true })).rejects.toMatchObject({
      status: 0,
      message: 'ارتباط با سرور برقرار نشد. اتصال شبکه یا آدرس API را بررسی کنید.'
    });
  });

  it('does not attach Authorization when auth is not requested', async () => {
    const fetchMock = vi.fn(async (_url: string, init?: RequestInit) => {
      const headers = init?.headers as Record<string, string>;
      expect(headers.Authorization).toBeUndefined();
      expect(headers['Content-Type']).toBeUndefined();
      return jsonResponse(200, { ok: true });
    });
    vi.stubGlobal('fetch', fetchMock);

    await get('/api/public');
    expect(fetchMock).toHaveBeenCalledTimes(1);
  });
});
