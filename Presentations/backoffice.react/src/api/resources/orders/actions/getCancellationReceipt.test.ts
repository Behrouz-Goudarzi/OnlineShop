import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { configureApiSession } from '../../../client';
import { getCancellationReceipt } from './getCancellationReceipt';

const orderId = '11111111-1111-4111-8111-111111111111';
const requestKey = '22222222-2222-4222-8222-222222222222';
const operationId = 'abcdefab-cdef-4abc-8def-abcdefabcdef';
const changedOperationId = 'abcdefab-cdef-4abc-8def-abcdefabcdee';

function jsonResponse(status: number, body: unknown): Response {
  return {
    status,
    ok: status >= 200 && status < 300,
    text: async () => JSON.stringify(body)
  } as Response;
}

function textResponse(status: number, body: string): Response {
  return {
    status,
    ok: status >= 200 && status < 300,
    text: async () => body
  } as Response;
}

function receipt(restockConfirmation: 'confirmed' | 'unconfirmed' = 'confirmed', extra: Record<string, unknown> = {}) {
  return { operationId, cancellationApplied: true, restockConfirmation, extraSecret: 'ignored', ...extra };
}

describe('getCancellationReceipt', () => {
  const refresh = vi.fn(async () => 'fresh-token');
  const sessionExpired = vi.fn();

  beforeEach(() => {
    refresh.mockClear();
    sessionExpired.mockClear();
    configureApiSession({ getAccessToken: () => 'access-token', refresh, onSessionExpired: sessionExpired });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it.each(['confirmed', 'unconfirmed'] as const)('accepts only the receipt fields for %s', async confirmation => {
    const fetchMock = vi.fn(async () => jsonResponse(200, receipt(confirmation)));
    vi.stubGlobal('fetch', fetchMock);

    await expect(getCancellationReceipt(orderId, requestKey)).resolves.toEqual({
      kind: 'receipt', operationId, cancellationApplied: true, restockConfirmation: confirmation
    });
    expect(fetchMock).toHaveBeenCalledTimes(1);
    const [url, init] = fetchMock.mock.calls[0] as unknown as [string, RequestInit];
    expect(url).toBe(`https://localhost:7126/api/v2/orders/${orderId}/cancellation-receipt`);
    expect(init.method).toBe('GET');
    expect(init.body).toBeUndefined();
    expect(init.redirect).toBe('error');
    const headers = init.headers as Record<string, string>;
    expect(headers.Authorization).toBe('Bearer access-token');
    expect(headers['Idempotency-Key']).toBe(requestKey);
    expect(Object.keys(headers).filter(name => name.toLowerCase() === 'idempotency-key')).toHaveLength(1);
  });

  it.each([
    ['orderId', '', requestKey],
    ['orderId malformed', 'bad-order-id', requestKey],
    ['orderId zero', '00000000-0000-0000-0000-000000000000', requestKey],
    ['requestKey', orderId, ''],
    ['requestKey malformed', orderId, 'bad-key'],
    ['requestKey zero', orderId, '00000000-0000-0000-0000-000000000000']
  ])('rejects invalid %s before making a request', async (_name, invalidOrderId, invalidRequestKey) => {
    const fetchMock = vi.fn();
    vi.stubGlobal('fetch', fetchMock);

    await expect(getCancellationReceipt(invalidOrderId, invalidRequestKey)).rejects.toBeInstanceOf(TypeError);
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('rejects an invalid expected operation id before making a request', async () => {
    const fetchMock = vi.fn();
    vi.stubGlobal('fetch', fetchMock);

    await expect(getCancellationReceipt(orderId, requestKey, 'not-an-id')).rejects.toBeInstanceOf(TypeError);
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('returns a review result on an operation mismatch without replacing the expected id', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(200, receipt('confirmed', { operationId: changedOperationId }))));

    await expect(getCancellationReceipt(orderId, requestKey, operationId)).resolves.toEqual({
      kind: 'needs_review', expectedOperationId: operationId, receivedOperationId: changedOperationId
    });
  });

  it('matches the same operation UUID regardless of letter casing', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(200, receipt('confirmed', {
      operationId: operationId.toUpperCase()
    }))));

    await expect(getCancellationReceipt(orderId, requestKey, operationId)).resolves.toEqual({
      kind: 'receipt', operationId: operationId.toUpperCase(), cancellationApplied: true,
      restockConfirmation: 'confirmed'
    });
  });

  it.each([
    ['missing operation id', { cancellationApplied: true, restockConfirmation: 'confirmed' }],
    ['zero operation id', receipt('confirmed', { operationId: '00000000-0000-0000-0000-000000000000' })],
    ['false cancellation flag', receipt('confirmed', { cancellationApplied: false })],
    ['invalid restock state', receipt('confirmed', { restockConfirmation: 'pending' })],
    ['null body', null],
    ['array body', []]
  ])('rejects a malformed 200 body (%s)', async (_name, body) => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(200, body)));

    await expect(getCancellationReceipt(orderId, requestKey)).rejects.toThrow(/invalid cancellation receipt/i);
  });

  it('rejects malformed JSON from a 200 response', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => textResponse(200, '{')));

    await expect(getCancellationReceipt(orderId, requestKey)).rejects.toBeInstanceOf(SyntaxError);
  });

  it.each([201, 202, 204])('rejects a successful HTTP status other than 200 (%i)', async status => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(status, receipt())));

    await expect(getCancellationReceipt(orderId, requestKey)).rejects.toThrow(/unexpected HTTP status/i);
  });

  it('maps only 404 to not_found', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(404, { detail: 'must not be surfaced' })));

    await expect(getCancellationReceipt(orderId, requestKey)).resolves.toEqual({ kind: 'not_found' });
  });

  it('keeps 401 as an error and performs no refresh, second request, POST, or fallback', async () => {
    const fetchMock = vi.fn(async () => jsonResponse(401, { detail: 'unauthorized' }));
    vi.stubGlobal('fetch', fetchMock);

    await expect(getCancellationReceipt(orderId, requestKey)).rejects.toMatchObject({ status: 401 });

    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(fetchMock.mock.calls[0]?.[0]).toBe(`https://localhost:7126/api/v2/orders/${orderId}/cancellation-receipt`);
    expect((fetchMock.mock.calls[0]?.[1] as RequestInit).method).toBe('GET');
    expect(refresh).not.toHaveBeenCalled();
    expect(sessionExpired).not.toHaveBeenCalled();
  });

  it('rejects a missing access token before fetch without refresh or session-expired handling', async () => {
    const fetchMock = vi.fn();
    configureApiSession({ getAccessToken: () => null, refresh, onSessionExpired: sessionExpired });
    vi.stubGlobal('fetch', fetchMock);

    await expect(getCancellationReceipt(orderId, requestKey)).rejects.toMatchObject({ status: 401 });

    expect(fetchMock).not.toHaveBeenCalled();
    expect(refresh).not.toHaveBeenCalled();
    expect(sessionExpired).not.toHaveBeenCalled();
  });

  it('treats fetch redirect rejection as an error and never resends or falls back', async () => {
    const fetchMock = vi.fn(async () => { throw new TypeError('redirect rejected'); });
    vi.stubGlobal('fetch', fetchMock);

    await expect(getCancellationReceipt(orderId, requestKey)).rejects.toMatchObject({ status: 0 });

    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect((fetchMock.mock.calls[0]?.[1] as RequestInit).redirect).toBe('error');
    expect(refresh).not.toHaveBeenCalled();
    expect(sessionExpired).not.toHaveBeenCalled();
  });

  it.each([403, 500])('preserves HTTP error status %i', async status => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(status, { detail: 'request failed' })));

    await expect(getCancellationReceipt(orderId, requestKey)).rejects.toMatchObject({ status });
  });

  it('preserves network and abort failures without converting them to a receipt state', async () => {
    const controller = new AbortController();
    const fetchMock = vi.fn().mockRejectedValueOnce(new TypeError('offline'))
      .mockImplementationOnce((_url: string, init?: RequestInit) => {
        expect(init?.signal).toBe(controller.signal);
        return Promise.reject(new DOMException('aborted', 'AbortError'));
      });
    vi.stubGlobal('fetch', fetchMock);

    await expect(getCancellationReceipt(orderId, requestKey)).rejects.toMatchObject({ status: 0 });
    await expect(getCancellationReceipt(orderId, requestKey, undefined, controller.signal))
      .rejects.toMatchObject({ name: 'AbortError' });
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });
});
