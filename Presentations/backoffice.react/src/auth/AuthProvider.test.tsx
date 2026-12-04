import { act, render } from '@testing-library/react';
import { StrictMode } from 'react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createCancellationReceiptReference, inspectCancellationReceiptReference } from '../features/orders/cancellationReceiptReference';
import type { CurrentUser, TokenResponse } from '../api/types';
import { SESSION_STORAGE_KEY } from './tokenStorage';
import { AuthProvider, useAuth } from './AuthProvider';

const authMocks = vi.hoisted(() => ({
  configureApiSession: vi.fn(),
  getMe: vi.fn(),
  loginBackOffice: vi.fn(),
  logout: vi.fn(),
  refreshSession: vi.fn(),
  requestOtp: vi.fn(),
  verifyOtpBackOffice: vi.fn(),
  changePassword: vi.fn(),
  updateProfile: vi.fn(),
  startImpersonation: vi.fn(),
  clearPrivateBrowserData: vi.fn()
}));

vi.mock('../api/client', () => ({ configureApiSession: authMocks.configureApiSession }));
vi.mock('../api/resources/auth/actions/getMe', () => ({ getMe: authMocks.getMe }));
vi.mock('../api/resources/auth/actions/loginBackOffice', () => ({ loginBackOffice: authMocks.loginBackOffice }));
vi.mock('../api/resources/auth/actions/logout', () => ({ logout: authMocks.logout }));
vi.mock('../api/resources/auth/actions/refreshSession', () => ({ refreshSession: authMocks.refreshSession }));
vi.mock('../api/resources/auth/actions/requestOtp', () => ({ requestOtp: authMocks.requestOtp }));
vi.mock('../api/resources/auth/actions/verifyOtpBackOffice', () => ({ verifyOtpBackOffice: authMocks.verifyOtpBackOffice }));
vi.mock('../api/resources/auth/actions/changePassword', () => ({ changePassword: authMocks.changePassword }));
vi.mock('../api/resources/auth/actions/updateProfile', () => ({ updateProfile: authMocks.updateProfile }));
vi.mock('../api/resources/auth/actions/startImpersonation', () => ({ startImpersonation: authMocks.startImpersonation }));
vi.mock('../lib/privateBrowserData', () => ({ clearPrivateBrowserData: authMocks.clearPrivateBrowserData }));

const apiBaseUrl = 'https://localhost:7126';
const orderId = '11111111-1111-4111-8111-111111111111';
const requestKey = '22222222-2222-4222-8222-222222222222';
const operationId = '33333333-3333-4333-8333-333333333333';
const targetUserId = 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa';
const adminUser: CurrentUser = {
  id: 'abcdefab-cdef-4abc-8def-abcdefabcdef',
  email: 'admin@example.test',
  name: 'Admin',
  displayName: 'Admin',
  roles: ['Admin']
};
const impersonatedUser: CurrentUser = {
  id: targetUserId,
  email: 'operator@example.test',
  name: 'Operator',
  displayName: 'Operator',
  roles: ['BackOffice']
};

function tokens(label: string): TokenResponse {
  return { accessToken: `access-${label}`, refreshToken: `refresh-${label}-token-with-sufficient-length-000000`, expiresAt: '2030-01-01T00:00:00Z' };
}

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason?: unknown) => void;
  const promise = new Promise<T>((resolvePromise, rejectPromise) => {
    resolve = resolvePromise;
    reject = rejectPromise;
  });
  return { promise, resolve, reject };
}

let currentAuth: ReturnType<typeof useAuth>;
let nextSessionUuid = 0;

function AuthProbe() {
  currentAuth = useAuth();
  return null;
}

function mountAuthProvider() {
  return render(<AuthProvider><AuthProbe /></AuthProvider>);
}

function makeReference(operatorId = adminUser.id) {
  return createCancellationReceiptReference({ apiBaseUrl, operatorId, orderId, idempotencyKey: requestKey })!;
}

function makeContextReader(readSession: () => ReturnType<typeof currentAuth.getReceiptLookupSession>) {
  return () => ({ apiBaseUrl, orderId, session: readSession() });
}

function apiSessionBridge() {
  const calls = authMocks.configureApiSession.mock.calls;
  return calls[calls.length - 1][0] as {
    getAccessToken: () => string | null;
    refresh: () => Promise<string | null>;
  };
}

async function prepareReplacementProviders(impersonateA = false) {
  const providerA = mountAuthProvider();
  await signIn(adminUser, 'session-a');
  if (impersonateA) await act(async () => { await currentAuth.startImpersonation(targetUserId); });
  const authA = currentAuth;
  const bridgeA = apiSessionBridge();
  await act(async () => { providerA.unmount(); });
  const accessTokenAfterUnmount = bridgeA.getAccessToken();

  localStorage.removeItem(SESSION_STORAGE_KEY);
  mountAuthProvider();
  await signIn(adminUser, 'session-b');
  return { authA, bridgeA, accessTokenAfterUnmount, authB: currentAuth, bridgeB: apiSessionBridge() };
}

function authSideEffectCounts() {
  return {
    configureApiSession: authMocks.configureApiSession.mock.calls.length,
    login: authMocks.loginBackOffice.mock.calls.length,
    otp: authMocks.verifyOtpBackOffice.mock.calls.length,
    requestOtp: authMocks.requestOtp.mock.calls.length,
    logout: authMocks.logout.mock.calls.length,
    impersonation: authMocks.startImpersonation.mock.calls.length,
    refresh: authMocks.refreshSession.mock.calls.length,
    getMe: authMocks.getMe.mock.calls.length,
    updateProfile: authMocks.updateProfile.mock.calls.length,
    changePassword: authMocks.changePassword.mock.calls.length,
    privateDataClear: authMocks.clearPrivateBrowserData.mock.calls.length
  };
}

async function signIn(user = adminUser, tokenLabel = 'admin') {
  authMocks.getMe.mockResolvedValueOnce(user);
  authMocks.loginBackOffice.mockResolvedValueOnce(tokens(tokenLabel));
  await act(async () => { await currentAuth.login(user.email, 'password'); });
}

beforeEach(() => {
  vi.clearAllMocks();
  nextSessionUuid = 0;
  vi.stubGlobal('crypto', {
    randomUUID: vi.fn(() => `f0000000-0000-4000-8000-${String(++nextSessionUuid).padStart(12, '0')}`)
  } as unknown as Crypto);
  authMocks.configureApiSession.mockImplementation(() => undefined);
  authMocks.getMe.mockResolvedValue(adminUser);
  authMocks.loginBackOffice.mockResolvedValue(tokens('admin'));
  authMocks.logout.mockResolvedValue(undefined);
  authMocks.refreshSession.mockResolvedValue(tokens('refreshed'));
  authMocks.requestOtp.mockResolvedValue({ message: 'sent' });
  authMocks.verifyOtpBackOffice.mockResolvedValue(tokens('verified'));
  authMocks.changePassword.mockResolvedValue(undefined);
  authMocks.updateProfile.mockResolvedValue(undefined);
  authMocks.startImpersonation.mockResolvedValue({ accessToken: 'impersonated-access', expiresAt: '2030-01-01T00:00:00Z' });
  authMocks.clearPrivateBrowserData.mockResolvedValue(undefined);
});

afterEach(() => vi.unstubAllGlobals());

describe('AuthProvider receipt lookup session identity', () => {
  it.each(['login', 'verifyOtp'] as const)('rejects a retained %s function before side effects after unmount', async (operation) => {
    const { authA, authB, bridgeA, bridgeB, accessTokenAfterUnmount } = await prepareReplacementProviders();
    expect(accessTokenAfterUnmount).toBeNull();
    const sessionB = authB.getReceiptLookupSession();
    const persistedB = localStorage.getItem(SESSION_STORAGE_KEY);
    const effectsBefore = authSideEffectCounts();

    const attempt = operation === 'login'
      ? authA.login('old@example.test', 'password')
      : authA.verifyOtp('old@example.test', '123456');
    await expect(attempt).rejects.toThrow();

    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBe(persistedB);
    expect(authB.getReceiptLookupSession()).toEqual(sessionB);
    expect(authSideEffectCounts()).toEqual(effectsBefore);
    expect(apiSessionBridge()).toBe(bridgeB);
    expect(bridgeB.getAccessToken()).toBe(tokens('session-b').accessToken);
    expect(bridgeA.getAccessToken()).toBeNull();
  });

  it('blocks retained operational auth functions and the old bridge after unmount', async () => {
    const { authA, authB, bridgeA, bridgeB, accessTokenAfterUnmount } = await prepareReplacementProviders();
    expect(accessTokenAfterUnmount).toBeNull();
    const sessionB = authB.getReceiptLookupSession();
    const persistedB = localStorage.getItem(SESSION_STORAGE_KEY);
    const effectsBefore = authSideEffectCounts();

    expect(bridgeA.getAccessToken()).toBeNull();
    await expect(bridgeA.refresh()).resolves.toBeNull();
    await expect(authA.requestOtp('old@example.test')).rejects.toThrow();
    await authA.logout();
    await expect(authA.startImpersonation(targetUserId)).rejects.toThrow();
    await authA.endImpersonation();
    await authA.reloadUser();
    await authA.updateProfile('Stale profile');
    await authA.changePassword({ currentPassword: 'old', newPassword: 'new' });
    authA.clearAuthError();

    expect(authSideEffectCounts()).toEqual(effectsBefore);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBe(persistedB);
    expect(authB.getReceiptLookupSession()).toEqual(sessionB);
    expect(apiSessionBridge()).toBe(bridgeB);
    expect(bridgeB.getAccessToken()).toBe(tokens('session-b').accessToken);
    expect(bridgeA.getAccessToken()).toBeNull();
  });

  it('does not let a retained endImpersonation function start refresh after unmount', async () => {
    const { authA, authB, bridgeA, bridgeB, accessTokenAfterUnmount } = await prepareReplacementProviders(true);
    expect(accessTokenAfterUnmount).toBeNull();
    const sessionB = authB.getReceiptLookupSession();
    const persistedB = localStorage.getItem(SESSION_STORAGE_KEY);
    const effectsBefore = authSideEffectCounts();

    await authA.endImpersonation();

    expect(authSideEffectCounts()).toEqual(effectsBefore);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBe(persistedB);
    expect(authB.getReceiptLookupSession()).toEqual(sessionB);
    expect(apiSessionBridge()).toBe(bridgeB);
    expect(bridgeB.getAccessToken()).toBe(tokens('session-b').accessToken);
    expect(bridgeA.getAccessToken()).toBeNull();
  });

  it.each([
    ['successful', false],
    ['failed', true]
  ])('does not let a %s refresh from an unmounted provider mutate a new session', async (_label, failRefresh) => {
    const persistedA = JSON.stringify({ refreshToken: tokens('persisted-a').refreshToken, expiresAt: '2030-01-01T00:00:00Z' });
    localStorage.setItem(SESSION_STORAGE_KEY, persistedA);
    const pendingRefreshA = deferred<TokenResponse>();
    authMocks.refreshSession.mockReturnValueOnce(pendingRefreshA.promise);

    const providerA = mountAuthProvider();
    expect(authMocks.refreshSession).toHaveBeenCalledTimes(1);
    expect(authMocks.refreshSession).toHaveBeenCalledWith(tokens('persisted-a').refreshToken);
    await act(async () => { providerA.unmount(); });
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBe(persistedA);

    localStorage.removeItem(SESSION_STORAGE_KEY);
    mountAuthProvider();
    await signIn(adminUser, 'session-b');
    const readerB = currentAuth.getReceiptLookupSession;
    const sessionB = readerB();
    const persistedB = localStorage.getItem(SESSION_STORAGE_KEY);
    const privateDataClearCount = authMocks.clearPrivateBrowserData.mock.calls.length;
    const getMeCount = authMocks.getMe.mock.calls.length;
    expect(sessionB.sessionIdentity).not.toBeNull();
    expect(persistedB).not.toBeNull();

    await act(async () => {
      if (failRefresh) pendingRefreshA.reject(new Error('old provider refresh failed'));
      else pendingRefreshA.resolve(tokens('late-session-a'));
      for (let turn = 0; turn < 5; turn++) await Promise.resolve();
    });

    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBe(persistedB);
    expect(readerB()).toEqual(sessionB);
    expect(authMocks.clearPrivateBrowserData).toHaveBeenCalledTimes(privateDataClearCount);
    expect(authMocks.logout).not.toHaveBeenCalled();
    expect(authMocks.getMe).toHaveBeenCalledTimes(getMeCount);
  });

  it.each([
    ['a successful lookup', false],
    ['a failed lookup', true]
  ])('invalidates its reader on unmount for %s', async (_label, failLookup) => {
    const mountedProvider = mountAuthProvider();
    await signIn();

    const oldReader = currentAuth.getReceiptLookupSession;
    const oldIdentity = oldReader().sessionIdentity;
    const lateProfile = deferred<CurrentUser>();
    authMocks.getMe.mockReturnValueOnce(lateProfile.promise);
    let pendingProfile!: Promise<void>;
    await act(async () => { pendingProfile = currentAuth.reloadUser(); await Promise.resolve(); });
    const reference = makeReference();
    const response = deferred<{ kind: 'receipt'; operationId: string; cancellationApplied: true; restockConfirmation: 'confirmed' }>();
    const lookup = vi.fn(() => response.promise);
    const inspection = inspectCancellationReceiptReference(reference, makeContextReader(oldReader), lookup);
    expect(lookup).toHaveBeenCalledTimes(1);

    await act(async () => { mountedProvider.unmount(); });
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).not.toBeNull();
    expect(authMocks.logout).not.toHaveBeenCalled();

    mountAuthProvider();
    await signIn();
    expect(currentAuth.getReceiptLookupSession().sessionIdentity).not.toBe(oldIdentity);
    lateProfile.resolve({ ...adminUser, displayName: 'Late unmounted profile' });
    await act(async () => { await pendingProfile; });
    expect(oldReader()).toMatchObject({ status: 'loading', sessionIdentity: null, operatorId: null });
    const staleReaderLookup = vi.fn().mockResolvedValue({
      kind: 'receipt', operationId, cancellationApplied: true, restockConfirmation: 'confirmed'
    });
    await expect(inspectCancellationReceiptReference(reference, makeContextReader(oldReader), staleReaderLookup))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'context_unavailable' });
    expect(staleReaderLookup).not.toHaveBeenCalled();

    if (failLookup) response.reject(new Error('unmounted provider lookup detail'));
    else response.resolve({ kind: 'receipt', operationId, cancellationApplied: true, restockConfirmation: 'confirmed' });
    await expect(inspection).resolves.toEqual({ kind: 'manual_review_required', reason: 'context_changed' });
    expect(lookup).toHaveBeenCalledTimes(1);
  });

  it('completes persisted-session restoration under StrictMode with one refresh', async () => {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify({
      refreshToken: tokens('persisted').refreshToken,
      expiresAt: '2030-01-01T00:00:00Z'
    }));
    authMocks.refreshSession.mockResolvedValueOnce(tokens('strict-restored'));
    authMocks.getMe.mockResolvedValueOnce(adminUser);

    render(<StrictMode><AuthProvider><AuthProbe /></AuthProvider></StrictMode>);
    await act(async () => { await Promise.resolve(); await Promise.resolve(); });

    expect(authMocks.refreshSession).toHaveBeenCalledTimes(1);
    expect(authMocks.refreshSession).toHaveBeenCalledWith(tokens('persisted').refreshToken);
    expect(authMocks.getMe).toHaveBeenCalledTimes(1);
    expect(currentAuth.status).toBe('authenticated');
    expect(currentAuth.getReceiptLookupSession().sessionIdentity).not.toBeNull();
  });

  it.each([
    ['a successful lookup', false],
    ['a failed lookup', true]
  ])('suppresses %s after logout and a fresh login by the same operator', async (_label, failLookup) => {
    mountAuthProvider();
    await signIn();

    const readSession = currentAuth.getReceiptLookupSession;
    const firstSession = readSession();
    expect(firstSession.sessionIdentity).not.toBeNull();
    const reference = makeReference();
    const response = deferred<{ kind: 'receipt'; operationId: string; cancellationApplied: true; restockConfirmation: 'confirmed' }>();
    const lookup = vi.fn(() => response.promise);
    const inspection = inspectCancellationReceiptReference(reference, makeContextReader(readSession), lookup);
    expect(lookup).toHaveBeenCalledTimes(1);

    await act(async () => {
      await currentAuth.logout();
      await currentAuth.login(adminUser.email, 'password');
    });
    const secondSession = readSession();
    expect(secondSession.operatorId).toBe(firstSession.operatorId);
    expect(secondSession.sessionIdentity).not.toBe(firstSession.sessionIdentity);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).not.toContain(firstSession.sessionIdentity!);

    if (failLookup) response.reject(new Error('old session lookup detail'));
    else response.resolve({ kind: 'receipt', operationId, cancellationApplied: true, restockConfirmation: 'confirmed' });

    await expect(inspection).resolves.toEqual({ kind: 'manual_review_required', reason: 'context_changed' });
    expect(lookup).toHaveBeenCalledTimes(1);
  });

  it('keeps the identity stable after a successful refresh in the same session', async () => {
    mountAuthProvider();
    await signIn();

    const readSession = currentAuth.getReceiptLookupSession;
    const beforeRefresh = readSession();
    authMocks.refreshSession.mockResolvedValueOnce(tokens('rotated'));
    await act(async () => { await apiSessionBridge().refresh(); });

    expect(readSession().sessionIdentity).toBe(beforeRefresh.sessionIdentity);
    expect(readSession().operatorId).toBe(beforeRefresh.operatorId);
    const lookup = vi.fn().mockResolvedValue({
      kind: 'receipt' as const, operationId, cancellationApplied: true as const, restockConfirmation: 'confirmed' as const
    });
    await expect(inspectCancellationReceiptReference(makeReference(), makeContextReader(readSession), lookup))
      .resolves.toEqual({ kind: 'observed', observation: {
        kind: 'receipt', operationId, cancellationApplied: true, restockConfirmation: 'confirmed'
      } });
    expect(lookup).toHaveBeenCalledTimes(1);
  });

  it('does not apply a refresh response started by the previous login', async () => {
    mountAuthProvider();
    await signIn();
    const readSession = currentAuth.getReceiptLookupSession;
    const firstSession = readSession();
    const oldRefresh = deferred<TokenResponse>();
    authMocks.refreshSession.mockReturnValueOnce(oldRefresh.promise);
    let pendingRefresh!: Promise<string | null>;
    await act(async () => { pendingRefresh = apiSessionBridge().refresh(); await Promise.resolve(); });
    expect(authMocks.refreshSession).toHaveBeenCalledWith(tokens('admin').refreshToken);

    await act(async () => {
      await currentAuth.logout();
      authMocks.getMe.mockResolvedValueOnce(adminUser);
      authMocks.loginBackOffice.mockResolvedValueOnce(tokens('second-login'));
      await currentAuth.login(adminUser.email, 'password');
    });
    const secondSession = readSession();
    oldRefresh.resolve(tokens('stale-refresh'));
    await act(async () => { await expect(pendingRefresh).resolves.toBeNull(); });

    expect(secondSession.sessionIdentity).not.toBe(firstSession.sessionIdentity);
    expect(readSession().sessionIdentity).toBe(secondSession.sessionIdentity);
    expect(apiSessionBridge().getAccessToken()).toBe(tokens('second-login').accessToken);
  });

  it('invalidates the old identity as soon as a new account login starts', async () => {
    mountAuthProvider();
    await signIn();

    const readSession = currentAuth.getReceiptLookupSession;
    const previousIdentity = readSession().sessionIdentity;
    const nextLogin = deferred<TokenResponse>();
    authMocks.loginBackOffice.mockReturnValueOnce(nextLogin.promise);
    let pendingLogin!: Promise<CurrentUser>;
    await act(async () => { pendingLogin = currentAuth.login('operator@example.test', 'password'); await Promise.resolve(); });

    expect(readSession()).toMatchObject({ status: 'loading', sessionIdentity: null, operatorId: null });
    const lookup = vi.fn();
    await expect(inspectCancellationReceiptReference(makeReference(), makeContextReader(readSession), lookup))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'context_unavailable' });
    expect(lookup).not.toHaveBeenCalled();

    authMocks.getMe.mockResolvedValueOnce(impersonatedUser);
    nextLogin.resolve(tokens('operator'));
    await act(async () => { await pendingLogin; });
    expect(readSession().operatorId).toBe(impersonatedUser.id);
    expect(readSession().sessionIdentity).not.toBeNull();
    expect(readSession().sessionIdentity).not.toBe(previousIdentity);
  });

  it('ignores a late getMe response from the previous login', async () => {
    mountAuthProvider();
    await signIn();
    const readSession = currentAuth.getReceiptLookupSession;
    const firstSession = readSession();
    const oldProfile = deferred<CurrentUser>();
    authMocks.getMe.mockReturnValueOnce(oldProfile.promise);
    let pendingProfile!: Promise<void>;
    await act(async () => { pendingProfile = currentAuth.reloadUser(); await Promise.resolve(); });

    const currentProfile = { ...adminUser, displayName: 'Fresh login profile' };
    await act(async () => {
      await currentAuth.logout();
      authMocks.getMe.mockResolvedValueOnce(currentProfile);
      authMocks.loginBackOffice.mockResolvedValueOnce(tokens('fresh-login'));
      await currentAuth.login(adminUser.email, 'password');
    });
    const secondSession = readSession();
    oldProfile.resolve({ ...adminUser, displayName: 'Stale profile' });
    await act(async () => { await pendingProfile; });

    expect(secondSession.sessionIdentity).not.toBe(firstSession.sessionIdentity);
    expect(readSession().sessionIdentity).toBe(secondSession.sessionIdentity);
    expect(currentAuth.user?.displayName).toBe('Fresh login profile');
  });

  it('performs no receipt lookup while the session is unknown, signed out, or impersonating', async () => {
    mountAuthProvider();
    const readSession = currentAuth.getReceiptLookupSession;
    const lookup = vi.fn();
    const reference = makeReference();

    await expect(inspectCancellationReceiptReference(reference, makeContextReader(readSession), lookup))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'context_unavailable' });
    expect(lookup).not.toHaveBeenCalled();

    await signIn({ ...adminUser, id: 'not-a-uuid' }, 'malformed-operator');
    expect(readSession()).toMatchObject({ status: 'authenticated', sessionIdentity: null, operatorId: null, impersonating: false });
    await expect(inspectCancellationReceiptReference(reference, makeContextReader(readSession), lookup))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'context_unavailable' });
    expect(lookup).not.toHaveBeenCalled();

    await act(async () => { await currentAuth.logout(); });
    await signIn();
    await act(async () => { await currentAuth.logout(); });
    await expect(inspectCancellationReceiptReference(reference, makeContextReader(readSession), lookup))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'context_unavailable' });
    expect(lookup).not.toHaveBeenCalled();

    await signIn();
    const adminIdentityBeforeImpersonation = readSession().sessionIdentity;
    const start = deferred<{ accessToken: string; expiresAt: string; impersonatedUserId: string; impersonatedEmail: string; readOnly: true }>();
    authMocks.startImpersonation.mockReturnValueOnce(start.promise);
    let pendingImpersonation!: Promise<void>;
    await act(async () => { pendingImpersonation = currentAuth.startImpersonation(targetUserId); await Promise.resolve(); });
    expect(readSession()).toMatchObject({ status: 'authenticated', sessionIdentity: null, impersonating: true });
    await expect(inspectCancellationReceiptReference(reference, makeContextReader(readSession), lookup))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'context_unavailable' });
    expect(lookup).not.toHaveBeenCalled();

    authMocks.getMe.mockResolvedValueOnce(impersonatedUser);
    start.resolve({ accessToken: 'temporary-access', expiresAt: '2030-01-01T00:00:00Z', impersonatedUserId: targetUserId, impersonatedEmail: impersonatedUser.email, readOnly: true });
    await act(async () => { await pendingImpersonation; });
    expect(readSession()).toMatchObject({ status: 'authenticated', sessionIdentity: null, impersonating: true });
    await expect(inspectCancellationReceiptReference(reference, makeContextReader(readSession), lookup))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'context_unavailable' });
    expect(lookup).not.toHaveBeenCalled();

    authMocks.getMe.mockResolvedValueOnce(impersonatedUser);
    await act(async () => { await currentAuth.reloadUser(); });
    expect(readSession()).toMatchObject({ status: 'authenticated', sessionIdentity: null, operatorId: null, impersonating: true });
    await expect(inspectCancellationReceiptReference(reference, makeContextReader(readSession), lookup))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'context_unavailable' });
    expect(lookup).not.toHaveBeenCalled();

    authMocks.refreshSession.mockResolvedValueOnce(tokens('after-impersonation'));
    authMocks.getMe.mockResolvedValueOnce(adminUser);
    await act(async () => { await currentAuth.endImpersonation(); });
    expect(readSession().sessionIdentity).not.toBeNull();
    expect(readSession().sessionIdentity).not.toBe(adminIdentityBeforeImpersonation);
    expect(readSession().impersonating).toBe(false);
  });
});
