import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { configureApiSession } from '../../../client';
import { cancelOrderLinesV2 } from './cancelOrderLinesV2';

const orderId = '11111111-1111-4111-8111-111111111111';
const lineId = '22222222-2222-4222-8222-222222222222';
const key = '33333333-3333-4333-8333-333333333333';
const operationId = '44444444-4444-4444-8444-444444444444';
const lines = [{ orderLineId: lineId, quantity: 1 }];
const reason = 'operator request';

function jsonResponse(status: number, body: unknown): Response {
  return {
    status,
    ok: status >= 200 && status < 300,
    text: async () => JSON.stringify(body)
  } as Response;
}

function registeredResult(code: string, restockConfirmed: boolean, extra: Record<string, unknown> = {}) {
  return {
    code,
    operationId,
    cancellationApplied: true,
    restockConfirmed,
    status: 'Processing',
    statusTitle: 'در حال پردازش',
    canceledAmount: 300,
    totalCanceledAmount: 300,
    restockedLines: 1,
    ...extra
  };
}

describe('cancelOrderLinesV2', () => {
  beforeEach(() => {
    configureApiSession({
      getAccessToken: () => 'access-token',
      refresh: async () => null,
      onSessionExpired: () => undefined
    });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('sends one authenticated v2 POST with the caller key and unchanged body', async () => {
    const fetchMock = vi.fn(async () => jsonResponse(200, registeredResult('confirmed', true)));
    vi.stubGlobal('fetch', fetchMock);

    const result = await cancelOrderLinesV2(orderId, lines, reason, key);

    expect(result).toMatchObject({ code: 'confirmed', operationId, cancellationApplied: true, restockConfirmed: true });
    expect(fetchMock).toHaveBeenCalledTimes(1);
    const [url, init] = fetchMock.mock.calls[0] as unknown as [string, RequestInit];
    expect(url).toBe(`https://localhost:7126/api/v2/orders/${orderId}/cancel-lines`);
    expect(init.method).toBe('POST');
    expect(JSON.parse(String(init.body))).toEqual({ lines, reason });
    const headers = init.headers as Record<string, string>;
    expect(headers.Authorization).toBe('Bearer access-token');
    expect(headers['Idempotency-Key']).toBe(key);
    expect(Object.keys(headers).filter(name => name.toLowerCase() === 'idempotency-key')).toHaveLength(1);
  });

  it.each([
    ['confirmed', 200, registeredResult('confirmed', true)],
    ['pending', 202, registeredResult('restock_pending', false, {
      retryInstruction: 'Retry the same request with the same Idempotency-Key and body.'
    })],
    ['blocked', 409, registeredResult('restock_blocked', false)],
    ['idempotency conflict', 409, {
      code: 'idempotency_conflict',
      operationId: null,
      cancellationApplied: false,
      restockConfirmed: false
    }]
  ])('preserves the distinct %s server outcome', async (_name, status, body) => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(status, body)));

    const result = await cancelOrderLinesV2(orderId, lines, reason, key);

    expect(result).toMatchObject(body);
  });

  it.each([
    ['confirmed body on 202', 202, registeredResult('confirmed', true)],
    ['idempotency conflict body on 200', 200, {
      code: 'idempotency_conflict',
      operationId: null,
      cancellationApplied: false,
      restockConfirmed: false
    }]
  ])('rejects a result body paired with the wrong HTTP status: %s', async (_name, status, body) => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(status, body)));

    await expect(cancelOrderLinesV2(orderId, lines, reason, key)).rejects.toThrow(/unknown or inconsistent/i);
  });

  it.each(['', 'not-a-uuid', '00000000-0000-0000-0000-000000000000'])
    ('rejects an invalid caller key before fetch (%s)', async invalidKey => {
      const fetchMock = vi.fn();
      vi.stubGlobal('fetch', fetchMock);

      await expect(cancelOrderLinesV2(orderId, lines, reason, invalidKey)).rejects.toBeInstanceOf(TypeError);
      expect(fetchMock).not.toHaveBeenCalled();
    });

  it('rejects an unknown or inconsistent success body instead of reporting success', async () => {
    const fetchMock = vi.fn(async () => jsonResponse(200,
      registeredResult('confirmed', false)));
    vi.stubGlobal('fetch', fetchMock);

    await expect(cancelOrderLinesV2(orderId, lines, reason, key)).rejects.toThrow(/unknown or inconsistent/i);
    expect(fetchMock).toHaveBeenCalledTimes(1);
  });

  it('does not fall back to the legacy route after a v2 404', async () => {
    const fetchMock = vi.fn(async () => jsonResponse(404, { code: 'not_found' }));
    vi.stubGlobal('fetch', fetchMock);

    await expect(cancelOrderLinesV2(orderId, lines, reason, key)).rejects.toMatchObject({ status: 404 });
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(fetchMock.mock.calls[0]?.[0]).toContain('/api/v2/orders/');
  });

  it('does not auto-retry a lost response and an explicit retry reuses the same intent', async () => {
    const fetchMock = vi.fn()
      .mockRejectedValueOnce(new TypeError('network disconnected'))
      .mockResolvedValueOnce(jsonResponse(202, registeredResult('restock_pending', false, {
        retryInstruction: 'Retry the same request with the same Idempotency-Key and body.'
      })));
    vi.stubGlobal('fetch', fetchMock);

    await expect(cancelOrderLinesV2(orderId, lines, reason, key)).rejects.toMatchObject({ status: 0 });
    expect(fetchMock).toHaveBeenCalledTimes(1);

    const retryResult = await cancelOrderLinesV2(orderId, lines, reason, key);
    expect(retryResult.code).toBe('restock_pending');
    expect(fetchMock).toHaveBeenCalledTimes(2);
    const [firstUrl, firstInit] = fetchMock.mock.calls[0] as unknown as [string, RequestInit];
    const [secondUrl, secondInit] = fetchMock.mock.calls[1] as unknown as [string, RequestInit];
    expect(secondUrl).toBe(firstUrl);
    expect(secondInit.method).toBe(firstInit.method);
    expect(secondInit.body).toBe(firstInit.body);
    expect((secondInit.headers as Record<string, string>)['Idempotency-Key'])
      .toBe((firstInit.headers as Record<string, string>)['Idempotency-Key']);
    expect(JSON.parse(String(secondInit.body))).toEqual({ lines, reason });
  });

  it('keeps the same key and body when the HTTP client retries after a successful 401 refresh', async () => {
    let token = 'old-token';
    const refresh = vi.fn(async () => {
      token = 'fresh-token';
      return token;
    });
    configureApiSession({ getAccessToken: () => token, refresh, onSessionExpired: vi.fn() });
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(jsonResponse(401, { detail: 'expired' }))
      .mockResolvedValueOnce(jsonResponse(200, registeredResult('confirmed', true)));
    vi.stubGlobal('fetch', fetchMock);

    await expect(cancelOrderLinesV2(orderId, lines, reason, key)).resolves.toMatchObject({
      code: 'confirmed', operationId, restockConfirmed: true
    });

    expect(refresh).toHaveBeenCalledTimes(1);
    expect(fetchMock).toHaveBeenCalledTimes(2);
    const [firstUrl, firstInit] = fetchMock.mock.calls[0] as unknown as [string, RequestInit];
    const [secondUrl, secondInit] = fetchMock.mock.calls[1] as unknown as [string, RequestInit];
    expect(secondUrl).toBe(firstUrl);
    expect(secondInit.method).toBe(firstInit.method);
    expect(secondInit.body).toBe(firstInit.body);
    expect((firstInit.headers as Record<string, string>)['Idempotency-Key']).toBe(key);
    expect((secondInit.headers as Record<string, string>)['Idempotency-Key']).toBe(key);
    expect((firstInit.headers as Record<string, string>).Authorization).toBe('Bearer old-token');
    expect((secondInit.headers as Record<string, string>).Authorization).toBe('Bearer fresh-token');
  });

  it('sends only contract line fields and keeps the full request body stable across 401 refresh', async () => {
    let token = 'old-token';
    const display = { label: 'Rice' };
    const draftLines = [{ orderLineId: lineId, quantity: 1, display }];
    const refresh = vi.fn(async () => {
      display.label = 'Changed during refresh';
      draftLines[0].quantity = 8;
      token = 'fresh-token';
      return 'fresh-token';
    });
    configureApiSession({ getAccessToken: () => token, refresh, onSessionExpired: vi.fn() });
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(jsonResponse(401, { detail: 'expired' }))
      .mockResolvedValueOnce(jsonResponse(200, registeredResult('confirmed', true)));
    vi.stubGlobal('fetch', fetchMock);

    await expect(cancelOrderLinesV2(orderId, draftLines, reason, key)).resolves.toMatchObject({
      code: 'confirmed', operationId, restockConfirmed: true
    });

    expect(refresh).toHaveBeenCalledTimes(1);
    expect(fetchMock).toHaveBeenCalledTimes(2);
    const [firstUrl, firstInit] = fetchMock.mock.calls[0] as unknown as [string, RequestInit];
    const [secondUrl, secondInit] = fetchMock.mock.calls[1] as unknown as [string, RequestInit];
    const expectedBody = JSON.stringify({ lines: [{ orderLineId: lineId, quantity: 1 }], reason });
    expect(firstUrl).toBe(`https://localhost:7126/api/v2/orders/${orderId}/cancel-lines`);
    expect(secondUrl).toBe(firstUrl);
    expect(firstInit.body).toBe(expectedBody);
    expect(secondInit.body).toBe(expectedBody);
    expect((firstInit.headers as Record<string, string>)['Idempotency-Key']).toBe(key);
    expect((secondInit.headers as Record<string, string>)['Idempotency-Key']).toBe(key);
    expect((secondInit.headers as Record<string, string>).Authorization).toBe('Bearer fresh-token');
  });

  it('reuses a body snapshot if the caller mutates lines while auth refresh is pending', async () => {
    const mutableLines = [{ orderLineId: lineId, quantity: 1 }];
    const refresh = vi.fn(async () => {
      mutableLines[0].quantity = 2;
      mutableLines.push({ orderLineId: '55555555-5555-4555-8555-555555555555', quantity: 1 });
      return 'fresh-token';
    });
    configureApiSession({ getAccessToken: () => 'old-token', refresh, onSessionExpired: vi.fn() });
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(jsonResponse(401, { detail: 'expired' }))
      .mockResolvedValueOnce(jsonResponse(200, registeredResult('confirmed', true)));
    vi.stubGlobal('fetch', fetchMock);

    await expect(cancelOrderLinesV2(orderId, mutableLines, reason, key)).resolves.toMatchObject({
      code: 'confirmed', operationId, restockConfirmed: true
    });

    expect(fetchMock).toHaveBeenCalledTimes(2);
    const [firstUrl, firstInit] = fetchMock.mock.calls[0] as unknown as [string, RequestInit];
    const [secondUrl, secondInit] = fetchMock.mock.calls[1] as unknown as [string, RequestInit];
    expect(secondUrl).toBe(firstUrl);
    expect((secondInit.headers as Record<string, string>)['Idempotency-Key']).toBe(key);
    expect((firstInit.headers as Record<string, string>)['Idempotency-Key']).toBe(key);
    expect(secondInit.body).toBe(firstInit.body);
    expect(JSON.parse(String(firstInit.body))).toEqual({ lines: [{ orderLineId: lineId, quantity: 1 }], reason });
  });
});
