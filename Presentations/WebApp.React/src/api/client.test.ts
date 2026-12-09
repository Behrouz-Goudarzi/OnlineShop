import { afterEach, describe, expect, it, vi } from 'vitest';
import { configureApiSession, get } from './client';

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason?: unknown) => void;
  const promise = new Promise<T>((resolvePromise, rejectPromise) => {
    resolve = resolvePromise;
    reject = rejectPromise;
  });
  return { promise, resolve, reject };
}

const unauthorized = () => new Response(null, { status: 401 });
const success = () => new Response('{"ok":true}', {
  status: 200,
  headers: { 'Content-Type': 'application/json' }
});

describe('API authentication session generations', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
    configureApiSession({ getAccessToken: () => null, getGeneration: () => 0, refresh: async () => null });
  });

  it('does not retry an old request and keeps the new generation refresh flight coordinated', async () => {
    const old401 = deferred<Response>();
    const oldRefresh = deferred<string | null>();
    const currentRefresh = deferred<string | null>();
    let generation = 1;
    let accessToken = 'old-access';
    const refresh = vi.fn(async (requestedGeneration: number) => {
      const renewed = await (requestedGeneration === 1 ? oldRefresh.promise : currentRefresh.promise);
      if (requestedGeneration === generation && renewed) accessToken = renewed;
      return renewed;
    });
    configureApiSession({
      getAccessToken: () => accessToken,
      getGeneration: () => generation,
      refresh
    });

    const calls: Array<{ path: string; authorization: string | null }> = [];
    const transport = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const path = new URL(String(input)).pathname;
      const authorization = new Headers(init?.headers).get('Authorization');
      calls.push({ path, authorization });
      if (path.endsWith('/old-request')) return old401.promise;
      return authorization === 'Bearer current-access' ? success() : unauthorized();
    });
    vi.stubGlobal('fetch', transport);

    const oldRequest = get('/old-request', { auth: true }).catch(error => error);
    await vi.waitFor(() => expect(transport).toHaveBeenCalledTimes(1));
    old401.resolve(unauthorized());
    await vi.waitFor(() => expect(refresh).toHaveBeenCalledWith(1));

    generation = 2;
    accessToken = 'expired-current-access';
    const currentA = get('/current-a', { auth: true });
    const currentB = get('/current-b', { auth: true });
    await vi.waitFor(() => expect(refresh).toHaveBeenCalledWith(2));

    oldRefresh.resolve('stale-access');
    const oldError = await oldRequest;
    expect(oldError).toMatchObject({ status: 401 });

    const currentC = get('/current-c', { auth: true });
    await vi.waitFor(() => expect(calls.some(call => call.path.endsWith('/current-c'))).toBe(true));
    expect(refresh.mock.calls.filter(([requestedGeneration]) => requestedGeneration === 2)).toHaveLength(1);

    currentRefresh.resolve('current-access');
    await expect(Promise.all([currentA, currentB, currentC])).resolves.toEqual([
      { ok: true }, { ok: true }, { ok: true }
    ]);

    expect(refresh.mock.calls.map(([requestedGeneration]) => requestedGeneration)).toEqual([1, 2]);
    expect(calls.filter(call => call.path.endsWith('/old-request'))).toHaveLength(1);
    for (const path of ['/current-a', '/current-b', '/current-c']) {
      expect(calls.filter(call => call.path.endsWith(path))).toHaveLength(2);
    }
  });

  it('surfaces role revocation as 403 without refreshing the access token', async () => {
    const refresh = vi.fn(async () => 'unexpected-token');
    configureApiSession({
      getAccessToken: () => 'current-token',
      getGeneration: () => 1,
      refresh
    });
    vi.stubGlobal('fetch', vi.fn(async () => new Response('{"detail":"access denied"}', {
      status: 403,
      headers: { 'Content-Type': 'application/problem+json' }
    })));

    await expect(get('/api/admin/reports/dashboard', { auth: true })).rejects.toMatchObject({
      status: 403,
      message: 'access denied'
    });
    expect(refresh).not.toHaveBeenCalled();
  });
});
