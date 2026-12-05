import { afterEach, describe, expect, it, vi } from 'vitest';
import { configureApiSession } from '../../api/client';
import { API_BASE_URL } from '../../api/config';
import { prepareCancellationIntent, type PreparedCancellationContext } from './preparedCancellationIntent';

const orderA = '11111111-1111-4111-8111-111111111111';
const orderB = 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa';
const lineA = '22222222-2222-4222-8222-222222222222';
const lineB = 'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb';
const keyA = '33333333-3333-4333-8333-333333333333';
const keyB = '44444444-4444-4444-8444-444444444444';
const operatorA = '55555555-5555-4555-8555-555555555555';
const operatorB = '66666666-6666-4666-8666-666666666666';

function authenticatedContext(): PreparedCancellationContext {
  return {
    apiBaseUrl: API_BASE_URL,
    orderId: orderA,
    session: {
      status: 'authenticated',
      sessionIdentity: 'session-a',
      operatorId: operatorA,
      impersonating: false
    }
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

function stubUuid(...values: string[]) {
  const remaining = [...values];
  const randomUUID = vi.fn(() => remaining.shift() ?? '');
  vi.stubGlobal('crypto', { randomUUID } as unknown as Crypto);
  return randomUUID;
}

function setApiSession() {
  configureApiSession({
    getAccessToken: () => 'mock-access-token',
    refresh: async () => null,
    onSessionExpired: vi.fn()
  });
}

afterEach(() => {
  vi.unstubAllGlobals();
  configureApiSession({ getAccessToken: () => null, refresh: async () => null, onSessionExpired: () => undefined });
});

describe('prepared cancellation intent', () => {
  it('does not send when the reference is recorded without an approved retention location', async () => {
    stubUuid(keyA);
    const fetchMock = vi.fn<typeof fetch>();
    vi.stubGlobal('fetch', fetchMock);
    const context = authenticatedContext();
    const prepared = prepareCancellationIntent({
      getCurrentContext: () => context,
      lines: [{ orderLineId: lineA, quantity: 1 }]
    });

    expect(prepared.confirmManualRecording(prepared.reference)).toBe(true);
    expect((await prepared.send()).phase).toBe('prepared');
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('prepares before transfer, gates sending on this exact recorded reference, and preserves it after a lost response', async () => {
    const randomUUID = stubUuid(keyA, keyB);
    const fetchMock = vi.fn<typeof fetch>();
    vi.stubGlobal('fetch', fetchMock);
    setApiSession();

    const context = authenticatedContext();
    const mutableLines = [{ orderLineId: lineA, quantity: 2 }];
    const prepared = prepareCancellationIntent({
      getCurrentContext: () => context,
      lines: mutableLines,
      reason: 'operator reason'
    });
    const deliveredReference = prepared.reference;

    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(Object.keys(deliveredReference).sort()).toEqual([
      'apiBaseUrl', 'idempotencyKey', 'operatorId', 'orderId', 'version'
    ]);
    expect(deliveredReference).toEqual({
      version: 1,
      apiBaseUrl: API_BASE_URL,
      operatorId: operatorA,
      orderId: orderA,
      idempotencyKey: keyA
    });
    expect(fetchMock).not.toHaveBeenCalled();

    mutableLines[0].quantity = 9;
    mutableLines.push({ orderLineId: lineB, quantity: 1 });
    expect(prepared.request.lines).toEqual([{ orderLineId: lineA, quantity: 2 }]);

    const wrongReference = { ...deliveredReference, idempotencyKey: keyB };
    expect(prepared.confirmApprovedRetentionLocation(wrongReference)).toBe(false);
    expect(prepared.confirmManualRecording({ ...deliveredReference, extra: 'not allowed' })).toBe(false);
    expect((await prepared.send()).phase).toBe('prepared');
    expect(fetchMock).not.toHaveBeenCalled();

    expect(prepared.confirmApprovedRetentionLocation(deliveredReference)).toBe(true);
    expect((await prepared.send()).phase).toBe('prepared');
    expect(fetchMock).not.toHaveBeenCalled();
    expect(prepared.confirmManualRecording(deliveredReference)).toBe(true);
    expect(fetchMock).not.toHaveBeenCalled();

    const transfer = deferred<Response>();
    const requestStarted = deferred<void>();
    fetchMock.mockImplementationOnce(() => {
      requestStarted.resolve();
      return transfer.promise;
    });

    const firstSend = prepared.send();
    const secondSend = prepared.send();
    await requestStarted.promise;

    expect(prepared.getState().phase).toBe('sending');
    expect(fetchMock).toHaveBeenCalledTimes(1);
    const [url, init] = fetchMock.mock.calls[0] as [RequestInfo | URL, RequestInit];
    expect(String(url)).toBe(`${API_BASE_URL}/api/v2/orders/${orderA}/cancel-lines`);
    expect(init.method).toBe('POST');
    expect(JSON.parse(String(init.body))).toEqual({
      lines: [{ orderLineId: lineA, quantity: 2 }],
      reason: 'operator reason'
    });
    expect(init.headers).toMatchObject({ 'Idempotency-Key': deliveredReference.idempotencyKey });
    expect(deliveredReference.operatorId).toBe(context.session.operatorId);

    transfer.reject(new TypeError('mock transport disconnected'));
    const [firstResult, secondResult] = await Promise.all([firstSend, secondSend]);
    expect(firstResult.phase).toBe('outcome_unknown');
    expect(secondResult.phase).toBe('outcome_unknown');
    expect(firstResult.reference).toBe(deliveredReference);
    expect(prepared.reference).toBe(deliveredReference);
    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(fetchMock).toHaveBeenCalledTimes(1);

    expect((await prepared.send()).phase).toBe('outcome_unknown');
    expect(fetchMock).toHaveBeenCalledTimes(1);
  });

  it.each(['session', 'operator', 'order', 'api'] as const)(
    'permanently invalidates the prepared request if %s changes and then returns',
    async (dimension) => {
      const randomUUID = stubUuid(keyA);
      const fetchMock = vi.fn<typeof fetch>();
      vi.stubGlobal('fetch', fetchMock);
      let context = authenticatedContext();
      const initialContext = context;
      const prepared = prepareCancellationIntent({
        getCurrentContext: () => context,
        lines: [{ orderLineId: lineA, quantity: 1 }]
      });

      switch (dimension) {
        case 'session':
          context = { ...context, session: { ...context.session, sessionIdentity: 'session-b' } };
          break;
        case 'operator':
          context = { ...context, session: { ...context.session, operatorId: operatorB } };
          break;
        case 'order':
          context = { ...context, orderId: orderB };
          break;
        case 'api':
          context = { ...context, apiBaseUrl: 'https://different-api.example.test' };
          break;
      }

      prepared.observeContext(context);
      context = initialContext;
      prepared.observeContext(context);

      expect(prepared.getState().phase).toBe('invalidated');
      expect(prepared.confirmApprovedRetentionLocation(prepared.reference)).toBe(false);
      expect(prepared.confirmManualRecording(prepared.reference)).toBe(false);
      expect((await prepared.send()).phase).toBe('invalidated');
      expect(randomUUID).toHaveBeenCalledTimes(1);
      expect(fetchMock).not.toHaveBeenCalled();
    }
  );

  it('rejects impersonated preparation without creating a key', () => {
    const randomUUID = stubUuid(keyA);
    const authenticated = authenticatedContext();
    const context: PreparedCancellationContext = {
      ...authenticated,
      session: { ...authenticated.session, impersonating: true }
    };

    expect(() => prepareCancellationIntent({
      getCurrentContext: () => context,
      lines: [{ orderLineId: lineA, quantity: 1 }]
    })).toThrow(/authenticated operator/i);
    expect(randomUUID).not.toHaveBeenCalled();
  });

  it('makes no second POST or refresh when the prepared v2 request receives 401', async () => {
    const randomUUID = stubUuid(keyA);
    const refresh = vi.fn(async () => 'refreshed-access-token');
    configureApiSession({
      getAccessToken: () => 'initial-access-token',
      refresh,
      onSessionExpired: vi.fn()
    });
    const fetchMock = vi.fn<typeof fetch>()
      .mockResolvedValueOnce(new Response('Unauthorized', { status: 401 }))
      .mockResolvedValueOnce(new Response(JSON.stringify({
        code: 'confirmed', operationId: keyB, cancellationApplied: true,
        restockConfirmed: true, status: 'Processing', statusTitle: 'Processing',
        canceledAmount: 1, totalCanceledAmount: 1, restockedLines: 1
      }), { status: 200, headers: { 'Content-Type': 'application/json' } }));
    vi.stubGlobal('fetch', fetchMock);
    const prepared = prepareCancellationIntent({
      getCurrentContext: authenticatedContext,
      lines: [{ orderLineId: lineA, quantity: 1 }]
    });
    prepared.confirmApprovedRetentionLocation(prepared.reference);
    prepared.confirmManualRecording(prepared.reference);

    const state = await prepared.send();
    expect(state.reference).toBe(prepared.reference);
    expect(fetchMock.mock.calls[0][1]).toMatchObject({ method: 'POST', redirect: 'error' });
    expect(fetchMock.mock.calls[0][1].headers).toMatchObject({ 'Idempotency-Key': prepared.reference.idempotencyKey });
    expect({ fetchCount: fetchMock.mock.calls.length, refreshCount: refresh.mock.calls.length, phase: state.phase })
      .toEqual({ fetchCount: 1, refreshCount: 0, phase: 'outcome_unknown' });
    expect((await prepared.send()).phase).toBe('outcome_unknown');
    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(refresh).not.toHaveBeenCalled();
    expect(fetchMock).toHaveBeenCalledTimes(1);
  });

  it('does not fetch when the prepared request has no access token', async () => {
    stubUuid(keyA);
    const refresh = vi.fn(async () => 'unexpected-refresh-token');
    configureApiSession({ getAccessToken: () => null, refresh, onSessionExpired: vi.fn() });
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(new Response('{}', { status: 200 }));
    vi.stubGlobal('fetch', fetchMock);
    const prepared = prepareCancellationIntent({
      getCurrentContext: authenticatedContext,
      lines: [{ orderLineId: lineA, quantity: 1 }]
    });
    prepared.confirmApprovedRetentionLocation(prepared.reference);
    prepared.confirmManualRecording(prepared.reference);

    const state = await prepared.send();
    const firstCall = fetchMock.mock.calls[0];
    if (firstCall) expect(firstCall[1]?.headers).not.toHaveProperty('Authorization');
    expect({ fetchCount: fetchMock.mock.calls.length, refreshCount: refresh.mock.calls.length, phase: state.phase })
      .toEqual({ fetchCount: 0, refreshCount: 0, phase: 'outcome_unknown' });
  });
});
