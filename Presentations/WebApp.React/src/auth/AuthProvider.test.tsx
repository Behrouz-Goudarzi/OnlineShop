import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { get, post } from '../api/client';

const actions = vi.hoisted(() => ({
  getMe: vi.fn(), login: vi.fn(), logout: vi.fn(), refresh: vi.fn(),
  register: vi.fn(), requestOtp: vi.fn(), verifyOtp: vi.fn()
}));

vi.mock('../api/resources/auth/actions/getMe', () => ({ getMe: actions.getMe }));
vi.mock('../api/resources/auth/actions/login', () => ({ login: actions.login }));
vi.mock('../api/resources/auth/actions/logout', () => ({ logout: actions.logout }));
vi.mock('../api/resources/auth/actions/refresh', () => ({ refreshSession: actions.refresh }));
vi.mock('../api/resources/auth/actions/register', () => ({ register: actions.register }));
vi.mock('../api/resources/auth/actions/requestOtp', () => ({ requestOtp: actions.requestOtp }));
vi.mock('../api/resources/auth/actions/verifyOtp', () => ({ verifyOtp: actions.verifyOtp }));

import { AuthProvider, useAuth } from './AuthProvider';

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason?: unknown) => void;
  const promise = new Promise<T>((resolvePromise, rejectPromise) => {
    resolve = resolvePromise;
    reject = rejectPromise;
  });
  return { promise, resolve, reject };
}

const tokenResponse = (account: string) => ({
  accessToken: `${account}-access-token`,
  refreshToken: `${account}-refresh-token-${'x'.repeat(48)}`,
  expiresAt: '2026-12-03T12:00:00Z'
});

const currentUser = (account: string) => ({
  id: `id-${account}`, email: `${account}@example.test`, name: account,
  displayName: account, roles: ['Customer']
});

function AuthProbe() {
  const auth = useAuth();
  return <>
    <output aria-label="auth-state">{`${auth.status}:${auth.user?.name ?? 'none'}`}</output>
    <button onClick={() => void auth.logout()}>logout</button>
    <button onClick={() => void auth.login('new@example.test', 'fake-password')}>login-new</button>
    <button onClick={() => void get('/api/test/protected', { auth: true })}>protected-request</button>
  </>;
}

function renderProvider() {
  return render(<AuthProvider><AuthProbe /></AuthProvider>);
}

function persistOldSession() {
  window.localStorage.setItem('onlineshop.session', JSON.stringify({
    refreshToken: `old-refresh-token-${'x'.repeat(48)}`,
    expiresAt: null
  }));
}

describe('AuthProvider session generation guards', () => {
  beforeEach(() => {
    window.localStorage.clear();
    actions.getMe.mockReset();
    actions.login.mockReset();
    actions.logout.mockReset().mockResolvedValue(undefined);
    actions.refresh.mockReset();
    actions.register.mockReset().mockResolvedValue(undefined);
    actions.requestOtp.mockReset();
    actions.verifyOtp.mockReset();
  });

  afterEach(() => {
    cleanup();
    window.localStorage.clear();
  });

  it('does not restore a session when startup refresh succeeds after logout', async () => {
    const startupRefresh = deferred<ReturnType<typeof tokenResponse>>();
    persistOldSession();
    actions.refresh.mockReturnValueOnce(startupRefresh.promise);

    renderProvider();
    await waitFor(() => expect(actions.refresh).toHaveBeenCalledOnce());
    fireEvent.click(screen.getByRole('button', { name: 'logout' }));
    await waitFor(() => expect(screen.getByLabelText('auth-state').textContent).toBe('anonymous:none'));

    await act(async () => { startupRefresh.resolve(tokenResponse('old')); });

    expect(screen.getByLabelText('auth-state').textContent).toBe('anonymous:none');
    expect(window.localStorage.getItem('onlineshop.session')).toBeNull();
    expect(actions.getMe).not.toHaveBeenCalled();
  });

  it('ignores a prior getMe success after a replacement account is authenticated', async () => {
    const previousUserLookup = deferred<ReturnType<typeof currentUser>>();
    persistOldSession();
    actions.refresh.mockResolvedValueOnce(tokenResponse('old'));
    actions.getMe
      .mockReturnValueOnce(previousUserLookup.promise)
      .mockResolvedValueOnce(currentUser('new'));
    actions.login.mockResolvedValueOnce(tokenResponse('new'));

    renderProvider();
    await waitFor(() => expect(actions.getMe).toHaveBeenCalledTimes(1));
    fireEvent.click(screen.getByRole('button', { name: 'login-new' }));
    await waitFor(() => expect(screen.getByLabelText('auth-state').textContent).toBe('authenticated:new'));
    const replacementStorage = window.localStorage.getItem('onlineshop.session');

    await act(async () => { previousUserLookup.resolve(currentUser('old')); });

    expect(screen.getByLabelText('auth-state').textContent).toBe('authenticated:new');
    expect(window.localStorage.getItem('onlineshop.session')).toBe(replacementStorage);
  });

  it('does not clear a replacement account when the old startup refresh fails late', async () => {
    const startupRefresh = deferred<ReturnType<typeof tokenResponse>>();
    persistOldSession();
    actions.refresh.mockReturnValueOnce(startupRefresh.promise);
    actions.login.mockResolvedValueOnce(tokenResponse('new'));
    actions.getMe.mockResolvedValueOnce(currentUser('new'));

    renderProvider();
    await waitFor(() => expect(actions.refresh).toHaveBeenCalledOnce());
    fireEvent.click(screen.getByRole('button', { name: 'login-new' }));
    await waitFor(() => expect(screen.getByLabelText('auth-state').textContent).toBe('authenticated:new'));
    const replacementStorage = window.localStorage.getItem('onlineshop.session');

    await act(async () => { startupRefresh.reject(new Error('synthetic refresh failure')); });

    expect(screen.getByLabelText('auth-state').textContent).toBe('authenticated:new');
    expect(window.localStorage.getItem('onlineshop.session')).toBe(replacementStorage);
  });

  it('does not clear a replacement account when the old startup getMe fails late', async () => {
    const previousUserLookup = deferred<ReturnType<typeof currentUser>>();
    persistOldSession();
    actions.refresh.mockResolvedValueOnce(tokenResponse('old'));
    actions.getMe
      .mockReturnValueOnce(previousUserLookup.promise)
      .mockResolvedValueOnce(currentUser('new'));
    actions.login.mockResolvedValueOnce(tokenResponse('new'));

    renderProvider();
    await waitFor(() => expect(actions.getMe).toHaveBeenCalledTimes(1));
    fireEvent.click(screen.getByRole('button', { name: 'login-new' }));
    await waitFor(() => expect(screen.getByLabelText('auth-state').textContent).toBe('authenticated:new'));
    const replacementStorage = window.localStorage.getItem('onlineshop.session');

    await act(async () => { previousUserLookup.reject(new Error('synthetic profile failure')); });

    expect(screen.getByLabelText('auth-state').textContent).toBe('authenticated:new');
    expect(window.localStorage.getItem('onlineshop.session')).toBe(replacementStorage);
  });

  it('shares startup refresh with a same-generation authenticated 401 request', async () => {
    const startupRefreshGate = deferred<void>();
    const protectedUnauthorized = deferred<void>();
    const refreshRequests: RequestInit[] = [];
    const protectedRequests: RequestInit[] = [];
    persistOldSession();
    actions.getMe.mockResolvedValueOnce(currentUser('old'));
    actions.refresh.mockImplementation((refreshToken: string) =>
      post('/api/auth/refresh', { refreshToken }));

    const transport = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const path = new URL(String(input)).pathname;
      if (path.endsWith('/api/auth/refresh')) {
        refreshRequests.push(init ?? {});
        await startupRefreshGate.promise;
        return new Response(JSON.stringify(tokenResponse('fresh')), {
          status: 200,
          headers: { 'Content-Type': 'application/json' }
        });
      }

      if (path.endsWith('/api/test/protected')) {
        protectedRequests.push(init ?? {});
        const authorization = new Headers(init?.headers).get('Authorization');
        if (authorization === 'Bearer fresh-access-token') {
          return new Response('{"ok":true}', {
            status: 200,
            headers: { 'Content-Type': 'application/json' }
          });
        }
        protectedUnauthorized.resolve();
        return new Response(null, { status: 401 });
      }

      throw new Error(`Unexpected fake transport path: ${path}`);
    });
    vi.stubGlobal('fetch', transport);

    try {
      renderProvider();
      await waitFor(() => expect(refreshRequests).toHaveLength(1));
      fireEvent.click(screen.getByRole('button', { name: 'protected-request' }));
      await protectedUnauthorized.promise;
      await new Promise(resolve => setTimeout(resolve, 0));

      expect(refreshRequests).toHaveLength(1);

      await act(async () => { startupRefreshGate.resolve(); });
      await waitFor(() => expect(protectedRequests).toHaveLength(2));
      expect(new Headers(protectedRequests[1]!.headers).get('Authorization')).toBe('Bearer fresh-access-token');
      expect(refreshRequests).toHaveLength(1);
    } finally {
      startupRefreshGate.resolve();
      cleanup();
      vi.unstubAllGlobals();
    }
  });
});
