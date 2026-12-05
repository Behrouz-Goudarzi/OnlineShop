import { act, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { CurrentUser, TokenResponse } from '../../api/types';
import { API_BASE_URL } from '../../api/config';
import { ApiError } from '../../api/errors';
import { getCancellationReceipt, type CancellationReceiptLookupResult } from '../../api/resources/orders/actions/getCancellationReceipt';
import { AuthProvider, useAuth } from '../../auth/AuthProvider';
import { CancellationReceiptLookup } from './CancellationReceiptLookup';
import { createCancellationReceiptReference, inspectCancellationReceiptReference } from './cancellationReceiptReference';

const authMocks = vi.hoisted(() => ({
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

vi.mock('../../api/resources/auth/actions/getMe', () => ({ getMe: authMocks.getMe }));
vi.mock('../../api/resources/auth/actions/loginBackOffice', () => ({ loginBackOffice: authMocks.loginBackOffice }));
vi.mock('../../api/resources/auth/actions/logout', () => ({ logout: authMocks.logout }));
vi.mock('../../api/resources/auth/actions/refreshSession', () => ({ refreshSession: authMocks.refreshSession }));
vi.mock('../../api/resources/auth/actions/requestOtp', () => ({ requestOtp: authMocks.requestOtp }));
vi.mock('../../api/resources/auth/actions/verifyOtpBackOffice', () => ({ verifyOtpBackOffice: authMocks.verifyOtpBackOffice }));
vi.mock('../../api/resources/auth/actions/changePassword', () => ({ changePassword: authMocks.changePassword }));
vi.mock('../../api/resources/auth/actions/updateProfile', () => ({ updateProfile: authMocks.updateProfile }));
vi.mock('../../api/resources/auth/actions/startImpersonation', () => ({ startImpersonation: authMocks.startImpersonation }));
vi.mock('../../lib/privateBrowserData', () => ({ clearPrivateBrowserData: authMocks.clearPrivateBrowserData }));

const orderId = '11111111-1111-4111-8111-111111111111';
const otherOrderId = 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa';
const requestKey = '22222222-2222-4222-8222-222222222222';
const operationId = '33333333-3333-4333-8333-333333333333';
const otherOperatorId = '44444444-4444-4444-8444-444444444444';
const adminUser: CurrentUser = {
  id: 'abcdefab-cdef-4abc-8def-abcdefabcdef',
  email: 'admin@example.test',
  name: 'Admin',
  displayName: 'Admin',
  roles: ['Admin']
};
const impersonatedUser: CurrentUser = {
  id: 'aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee',
  email: 'operator@example.test',
  name: 'Operator',
  displayName: 'Operator',
  roles: ['BackOffice']
};

function tokens(label: string): TokenResponse {
  return {
    accessToken: `access-${label}`,
    refreshToken: `refresh-${label}-token-with-sufficient-length-000000`,
    expiresAt: '2030-01-01T00:00:00Z'
  };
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

function AuthProbe() {
  currentAuth = useAuth();
  return null;
}

function mountAuthProvider() {
  return render(<AuthProvider><AuthProbe /></AuthProvider>);
}

function mountAuthProviderWithLookup() {
  return render(<AuthProvider><><AuthProbe /><CancellationReceiptLookup orderId={orderId} /></></AuthProvider>);
}

async function signIn(tokenLabel: string) {
  authMocks.getMe.mockResolvedValueOnce(adminUser);
  authMocks.loginBackOffice.mockResolvedValueOnce(tokens(tokenLabel));
  await act(async () => { await currentAuth.login(adminUser.email, 'password'); });
}

function savedReference(operatorId: string) {
  return createCancellationReceiptReference({
    apiBaseUrl: API_BASE_URL,
    operatorId,
    orderId,
    idempotencyKey: requestKey,
    expectedOperationId: operationId
  })!;
}

function contextReader(readSession: () => ReturnType<typeof currentAuth.getReceiptLookupSession>, currentOrderId = orderId) {
  return () => ({ apiBaseUrl: API_BASE_URL, orderId: currentOrderId, session: readSession() });
}

function receiptResponse(): Response {
  const body: CancellationReceiptLookupResult = {
    kind: 'receipt', operationId, cancellationApplied: true, restockConfirmation: 'confirmed'
  };
  return new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } });
}

function capturedRequest() {
  const [input, init] = fetchMock.mock.calls[0] as [RequestInfo | URL, RequestInit];
  return { url: String(input), init };
}

let fetchMock: ReturnType<typeof vi.fn<typeof fetch>>;

beforeEach(() => {
  vi.clearAllMocks();
  fetchMock = vi.fn<typeof fetch>();
  vi.stubGlobal('fetch', fetchMock);
  authMocks.getMe.mockResolvedValue(adminUser);
  authMocks.loginBackOffice.mockResolvedValue(tokens('default'));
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

describe('cancellation receipt lookup through AuthProvider and the real HTTP client', () => {
  it('clears the visible receipt when a failed impersonation creates a fresh same-operator session', async () => {
    const view = mountAuthProviderWithLookup();
    await signIn('sample-a');
    const sessionA = currentAuth.getReceiptLookupSession();
    const reference = savedReference(sessionA.operatorId!);
    const textarea = view.container.querySelector('#cancellation-receipt-reference') as HTMLTextAreaElement;
    const submit = view.container.querySelector('button[type="submit"]') as HTMLButtonElement;
    fireEvent.change(textarea, { target: { value: JSON.stringify(reference) } });
    fetchMock.mockResolvedValueOnce(receiptResponse());
    fireEvent.click(submit);

    expect(await screen.findByText('رسید ثبت لغو را تأیید می‌کند.')).toBeTruthy();
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(textarea).toHaveValue(JSON.stringify(reference));

    authMocks.startImpersonation.mockRejectedValueOnce(new Error('impersonation unavailable'));
    await act(async () => {
      await expect(currentAuth.startImpersonation(impersonatedUser.id)).rejects.toThrow('impersonation unavailable');
    });

    const sessionB = currentAuth.getReceiptLookupSession();
    expect(sessionB).toMatchObject({ status: 'authenticated', operatorId: sessionA.operatorId, impersonating: false });
    expect(sessionB.sessionIdentity).not.toBe(sessionA.sessionIdentity);
    expect(textarea).toHaveValue('');
    expect(screen.queryByText('رسید ثبت لغو را تأیید می‌کند.')).toBeNull();
    expect(fetchMock).toHaveBeenCalledTimes(1);

    fireEvent.change(textarea, { target: { value: JSON.stringify(reference) } });
    fetchMock.mockResolvedValueOnce(receiptResponse());
    fireEvent.click(submit);
    expect(await screen.findByText('رسید ثبت لغو را تأیید می‌کند.')).toBeTruthy();
    expect(fetchMock).toHaveBeenCalledTimes(2);
    const request = fetchMock.mock.calls[1] as [RequestInfo | URL, RequestInit];
    expect(request[1].headers).toMatchObject({ 'Idempotency-Key': requestKey });
  });

  it('uses the saved reference for one explicit GET from a fresh same-operator session', async () => {
    const sampleA = mountAuthProvider();
    await signIn('sample-a');
    const sessionA = currentAuth.getReceiptLookupSession();
    const referenceA = savedReference(sessionA.operatorId!);
    const oldReader = currentAuth.getReceiptLookupSession;
    await act(async () => { sampleA.unmount(); });

    localStorage.removeItem('onlineshop.backoffice.session');
    mountAuthProvider();
    await signIn('sample-b');
    const sessionB = currentAuth.getReceiptLookupSession();
    const currentOrderId = orderId;
    const getCurrentContext = contextReader(currentAuth.getReceiptLookupSession, currentOrderId);

    expect(fetchMock).not.toHaveBeenCalled();
    expect(sessionB).toMatchObject({ status: 'authenticated', impersonating: false });
    expect(sessionB.operatorId).toBe(sessionA.operatorId);
    expect(sessionB.sessionIdentity).not.toBe(sessionA.sessionIdentity);
    expect(referenceA).toMatchObject({ apiBaseUrl: API_BASE_URL, operatorId: sessionA.operatorId, orderId: currentOrderId, idempotencyKey: requestKey });
    expect(oldReader()).toMatchObject({ status: 'loading', sessionIdentity: null, operatorId: null });

    fetchMock.mockResolvedValueOnce(receiptResponse());
    await expect(inspectCancellationReceiptReference(referenceA, getCurrentContext, getCancellationReceipt))
      .resolves.toEqual({ kind: 'observed', observation: {
        kind: 'receipt', operationId, cancellationApplied: true, restockConfirmation: 'confirmed'
      } });

    expect(fetchMock).toHaveBeenCalledTimes(1);
    const request = capturedRequest();
    expect(request.url).toBe(`${API_BASE_URL}/api/v2/orders/${currentOrderId}/cancellation-receipt`);
    expect(request.init.method).toBe('GET');
    expect(request.init.headers).toMatchObject({
      Accept: 'application/json',
      Authorization: `Bearer ${tokens('sample-b').accessToken}`,
      'Idempotency-Key': requestKey
    });
    expect(request.init.body).toBeUndefined();
    expect(authMocks.refreshSession).not.toHaveBeenCalled();
  });

  it.each([
    ['success', false],
    ['failure', true]
  ])('suppresses an in-flight session A %s after unmount and a same-operator B login', async (_outcome, failLookup) => {
    const sampleA = mountAuthProvider();
    await signIn('sample-a');
    const readerA = currentAuth.getReceiptLookupSession;
    const referenceA = savedReference(readerA().operatorId!);
    const response = deferred<Response>();
    const requestStarted = deferred<void>();
    fetchMock.mockImplementationOnce(() => {
      requestStarted.resolve();
      return response.promise;
    });
    const inspectionA = inspectCancellationReceiptReference(
      referenceA,
      contextReader(readerA),
      getCancellationReceipt
    );
    await requestStarted.promise;
    expect(fetchMock).toHaveBeenCalledTimes(1);

    await act(async () => { sampleA.unmount(); });
    localStorage.removeItem('onlineshop.backoffice.session');
    mountAuthProvider();
    await signIn('sample-b');
    expect(currentAuth.getReceiptLookupSession().operatorId).toBe(referenceA.operatorId);

    if (failLookup) response.reject(new TypeError('old session network detail'));
    else response.resolve(receiptResponse());
    await expect(inspectionA).resolves.toEqual({
      kind: 'manual_review_required', reason: 'context_changed'
    });
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(authMocks.refreshSession).not.toHaveBeenCalled();
  });

  it('rejects absent, malformed, mismatched, and impersonated references before fetch', async () => {
    const sampleA = mountAuthProvider();
    await signIn('sample-a');
    const referenceA = savedReference(currentAuth.getReceiptLookupSession().operatorId!);
    await act(async () => { sampleA.unmount(); });
    localStorage.removeItem('onlineshop.backoffice.session');
    mountAuthProvider();
    await signIn('sample-b');

    await expect(inspectCancellationReceiptReference(undefined, contextReader(currentAuth.getReceiptLookupSession), getCancellationReceipt))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'invalid_reference' });
    await expect(inspectCancellationReceiptReference(
      { ...referenceA, extra: 'not part of a receipt reference' },
      contextReader(currentAuth.getReceiptLookupSession), getCancellationReceipt
    )).resolves.toEqual({ kind: 'manual_review_required', reason: 'invalid_reference' });
    await expect(inspectCancellationReceiptReference(
      referenceA,
      contextReader(currentAuth.getReceiptLookupSession, otherOrderId),
      getCancellationReceipt
    )).resolves.toEqual({ kind: 'manual_review_required', reason: 'context_mismatch' });
    await expect(inspectCancellationReceiptReference(
      referenceA,
      () => ({
        apiBaseUrl: API_BASE_URL,
        orderId,
        session: { ...currentAuth.getReceiptLookupSession(), operatorId: otherOperatorId }
      }),
      getCancellationReceipt
    )).resolves.toEqual({ kind: 'manual_review_required', reason: 'context_mismatch' });

    await act(async () => { await currentAuth.startImpersonation(impersonatedUser.id); });
    await expect(inspectCancellationReceiptReference(referenceA, contextReader(currentAuth.getReceiptLookupSession), getCancellationReceipt))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'context_unavailable' });
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('keeps 404 as not_found, does not refresh or resend on 401, and preserves network errors', async () => {
    mountAuthProvider();
    await signIn('sample-b');
    const referenceB = savedReference(currentAuth.getReceiptLookupSession().operatorId!);
    const getCurrentContext = contextReader(currentAuth.getReceiptLookupSession);
    expect(fetchMock).not.toHaveBeenCalled();

    fetchMock.mockResolvedValueOnce(new Response(null, { status: 404 }));
    await expect(inspectCancellationReceiptReference(referenceB, getCurrentContext, getCancellationReceipt))
      .resolves.toEqual({ kind: 'observed', observation: { kind: 'not_found' } });
    expect(fetchMock).toHaveBeenCalledTimes(1);

    fetchMock.mockResolvedValueOnce(new Response('Unauthorized', { status: 401 }));
    await expect(inspectCancellationReceiptReference(referenceB, getCurrentContext, getCancellationReceipt))
      .rejects.toMatchObject({ status: 401 });
    expect(fetchMock).toHaveBeenCalledTimes(2);
    expect(authMocks.refreshSession).not.toHaveBeenCalled();

    fetchMock.mockRejectedValueOnce(new TypeError('network unavailable'));
    let networkFailure: unknown;
    try {
      await inspectCancellationReceiptReference(referenceB, getCurrentContext, getCancellationReceipt);
    } catch (error) {
      networkFailure = error;
    }
    expect(networkFailure).toBeInstanceOf(ApiError);
    expect(networkFailure).toMatchObject({ status: 0 });
    expect(fetchMock).toHaveBeenCalledTimes(3);
    expect(fetchMock.mock.calls.map(([, init]) => init?.method)).toEqual(['GET', 'GET', 'GET']);
    expect(authMocks.refreshSession).not.toHaveBeenCalled();
  });
});
