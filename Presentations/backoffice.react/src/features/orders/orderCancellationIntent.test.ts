import { afterEach, describe, expect, it, vi } from 'vitest';
import type { CancelOrderLinesV2Result } from '../../api/resources/orders/actions/cancelOrderLinesV2';
import {
  createOrderCancellationIntentManager,
  type OrderCancellationIntentRequest,
  type SendOrderCancellationIntent
} from './orderCancellationIntent';

const orderA = '11111111-1111-4111-8111-111111111111';
const orderB = 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa';
const lineA = '22222222-2222-4222-8222-222222222222';
const lineB = 'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb';
const keyA = '33333333-3333-4333-8333-333333333333';
const keyB = '44444444-4444-4444-8444-444444444444';
const operationA = '55555555-5555-4555-8555-555555555555';
const orderWithLetters = 'abcdefab-cdef-4abc-8def-abcdefabcdef';
const operationWithLetters = '0123abcd-4567-489a-8bcd-0123456789ab';

function confirmed(operationId = operationA): CancelOrderLinesV2Result {
  return {
    code: 'confirmed',
    operationId,
    cancellationApplied: true,
    restockConfirmed: true,
    status: 'Processing',
    statusTitle: 'در حال پردازش',
    canceledAmount: 300,
    totalCanceledAmount: 300,
    restockedLines: 1
  };
}

function pending(operationId = operationA): CancelOrderLinesV2Result {
  return {
    code: 'restock_pending',
    operationId,
    cancellationApplied: true,
    restockConfirmed: false,
    status: 'Processing',
    statusTitle: 'در حال پردازش',
    canceledAmount: 300,
    totalCanceledAmount: 300,
    restockedLines: 0,
    retryInstruction: 'Retry the same request with the same key and body.'
  };
}

function blocked(operationId = operationA): CancelOrderLinesV2Result {
  return {
    code: 'restock_blocked',
    operationId,
    cancellationApplied: true,
    restockConfirmed: false,
    status: 'Processing',
    statusTitle: 'در حال پردازش',
    canceledAmount: 300,
    totalCanceledAmount: 300,
    restockedLines: 0
  };
}

function conflict(): CancelOrderLinesV2Result {
  return {
    code: 'idempotency_conflict',
    operationId: null,
    cancellationApplied: false,
    restockConfirmed: false
  };
}

function stubRandomUUID(...keys: string[]) {
  const remaining = [...keys];
  const randomUUID = vi.fn(() => remaining.shift() ?? '');
  vi.stubGlobal('crypto', { randomUUID } as unknown as Crypto);
  return randomUUID;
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

describe('order cancellation intent', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('retries the saved order, key, lines, and reason after the caller edits the form', async () => {
    const randomUUID = stubRandomUUID(keyA);
    const firstAttempt = deferred<CancelOrderLinesV2Result>();
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockReturnValueOnce(firstAttempt.promise)
      .mockResolvedValueOnce(confirmed());
    const manager = createOrderCancellationIntentManager(send);
    const draftLines = [
      { orderLineId: lineA, quantity: 1 },
      { orderLineId: lineB, quantity: 3 }
    ];
    let draftReason = 'operator request';

    const firstRun = manager.submitNewIntent(orderA, draftLines, draftReason);
    await Promise.resolve();
    expect(send).toHaveBeenCalledTimes(1);
    const originalRequest = send.mock.calls[0][0];
    expect(originalRequest).toEqual({
      orderId: orderA,
      lines: [
        { orderLineId: lineA, quantity: 1 },
        { orderLineId: lineB, quantity: 3 }
      ],
      reason: 'operator request',
      idempotencyKey: keyA
    });

    draftLines[0].quantity = 2;
    draftLines[1].orderLineId = lineA;
    draftLines[1].quantity = 99;
    draftLines.reverse();
    draftLines.push({ orderLineId: lineB, quantity: 1 });
    draftReason = 'changed after timeout';
    firstAttempt.reject(new Error('response lost'));

    const uncertain = await firstRun;
    expect(uncertain.phase).toBe('outcome_unknown');
    expect(uncertain.cancellationApplied).toBeNull();
    expect(uncertain.restockConfirmed).toBeNull();
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(() => manager.submitNewIntent(orderA, draftLines, draftReason)).toThrow(/previous cancellation intent/i);
    expect(randomUUID).toHaveBeenCalledTimes(1);

    const retried = await manager.retryIntent(orderA);
    const retryRequest = send.mock.calls[1][0];
    expect(retried.phase).toBe('confirmed');
    expect(send).toHaveBeenCalledTimes(2);
    expect(JSON.stringify(retryRequest)).toBe(JSON.stringify(originalRequest));
    expect(JSON.stringify({ lines: retryRequest.lines, reason: retryRequest.reason }))
      .toBe(JSON.stringify({ lines: originalRequest.lines, reason: originalRequest.reason }));
    expect(retryRequest.orderId).toBe(originalRequest.orderId);
    expect(retryRequest.idempotencyKey).toBe(originalRequest.idempotencyKey);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('snapshots only contract line fields for the first send and explicit retry', async () => {
    const randomUUID = stubRandomUUID(keyA);
    const firstAttempt = deferred<CancelOrderLinesV2Result>();
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockReturnValueOnce(firstAttempt.promise)
      .mockResolvedValueOnce(pending());
    const manager = createOrderCancellationIntentManager(send);
    const display = { label: 'Rice' };
    const draftLines = [{ orderLineId: lineA, quantity: 1, display }];
    const expectedRequest: OrderCancellationIntentRequest = {
      orderId: orderA,
      lines: [{ orderLineId: lineA, quantity: 1 }],
      reason: 'operator request',
      idempotencyKey: keyA
    };

    const firstRun = manager.submitNewIntent(orderA, draftLines, 'operator request');
    await Promise.resolve();
    expect(send).toHaveBeenCalledTimes(1);
    expect(send.mock.calls[0][0]).toEqual(expectedRequest);

    display.label = 'Changed after first attempt';
    draftLines[0].quantity = 7;
    firstAttempt.reject(new Error('response lost'));
    expect((await firstRun).phase).toBe('outcome_unknown');

    const retried = await manager.retryIntent(orderA);
    expect(retried.phase).toBe('restock_pending');
    expect(send).toHaveBeenCalledTimes(2);
    expect(send.mock.calls[1][0]).toEqual(expectedRequest);
    expect(send.mock.calls[1][0]).toEqual(send.mock.calls[0][0]);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('owns an immutable contract-only copy of the latest valid result', async () => {
    stubRandomUUID(keyA);
    const sourceResult = pending() as CancelOrderLinesV2Result & { diagnostic?: string };
    sourceResult.diagnostic = 'sender-owned data';
    const send = vi.fn<SendOrderCancellationIntent>().mockResolvedValue(sourceResult);
    const manager = createOrderCancellationIntentManager(send);

    const state = await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);
    expect(state.result).not.toBe(sourceResult);
    expect(state.result).toMatchObject({ code: 'restock_pending', operationId: operationA });
    expect(state.result).not.toHaveProperty('diagnostic');
    expect(Object.isFrozen(state.result)).toBe(true);

    expect(Reflect.set(sourceResult, 'operationId', '66666666-6666-4666-8666-666666666666')).toBe(true);
    expect(Reflect.set(state.result!, 'operationId', '66666666-6666-4666-8666-666666666666')).toBe(false);
    sourceResult.diagnostic = 'changed after send';

    expect(manager.getState(orderA)?.operationId).toBe(operationA);
    expect(manager.getState(orderA)?.result).toMatchObject({ code: 'restock_pending', operationId: operationA });
    expect(manager.getState(orderA)?.result).not.toHaveProperty('diagnostic');
  });

  it('coalesces a double click while the first request is in flight', async () => {
    const randomUUID = stubRandomUUID(keyA);
    const attempt = deferred<CancelOrderLinesV2Result>();
    const send = vi.fn<SendOrderCancellationIntent>(() => attempt.promise);
    const manager = createOrderCancellationIntentManager(send);

    const first = manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);
    const second = manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 3 }], 'another click');
    expect(second).toBe(first);

    await Promise.resolve();
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
    attempt.resolve(confirmed());
    await first;
  });

  it('uses one intent for UUID casing variants and reuses its request when retried', async () => {
    const randomUUID = stubRandomUUID(keyA);
    const firstAttempt = deferred<CancelOrderLinesV2Result>();
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockReturnValueOnce(firstAttempt.promise)
      .mockResolvedValueOnce(confirmed());
    const manager = createOrderCancellationIntentManager(send);

    const first = manager.submitNewIntent(orderWithLetters, [{ orderLineId: lineA, quantity: 1 }], 'original');
    const casingVariant = manager.submitNewIntent(orderWithLetters.toUpperCase(), [{ orderLineId: lineB, quantity: 9 }], 'other');
    expect(casingVariant).toBe(first);
    await Promise.resolve();
    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(send).toHaveBeenCalledTimes(1);

    firstAttempt.resolve(pending());
    const pendingState = await first;
    expect(pendingState.phase).toBe('restock_pending');

    const retried = await manager.retryIntent(orderWithLetters.toUpperCase());
    expect(retried.phase).toBe('confirmed');
    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(send).toHaveBeenCalledTimes(2);
    expect(send.mock.calls[1][0]).toEqual(send.mock.calls[0][0]);
    expect(manager.getState(orderWithLetters.toUpperCase())?.request.idempotencyKey).toBe(keyA);
  });

  it('rejects an unsupported order identifier before generating a key or sending', () => {
    const randomUUID = stubRandomUUID(keyA);
    const send = vi.fn<SendOrderCancellationIntent>().mockResolvedValue(confirmed());
    const manager = createOrderCancellationIntentManager(send);

    expect(() => manager.submitNewIntent('order-A', [{ orderLineId: lineA, quantity: 1 }], null))
      .toThrow(/order id/i);
    expect(randomUUID).not.toHaveBeenCalled();
    expect(send).not.toHaveBeenCalled();
    expect(manager.getState('order-A')).toBeUndefined();
  });

  it.each([
    ['restock_pending', pending],
    ['restock_blocked', blocked],
    ['confirmed', confirmed]
  ] as const)('does not accept a %s result for a different registered operation', async (_code, resultFactory) => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockResolvedValueOnce(pending(operationA))
      .mockResolvedValueOnce(resultFactory('66666666-6666-4666-8666-666666666666'));
    const manager = createOrderCancellationIntentManager(send);
    const lines = [{ orderLineId: lineA, quantity: 1 }];

    await manager.submitNewIntent(orderA, lines, 'original');
    const response = await manager.retryIntent(orderA);

    expect(response.phase).toBe('needs_review');
    expect(response.operationId).toBe(operationA);
    expect(response.result?.code).toBe('restock_pending');
    expect(response.result?.operationId).toBe(operationA);
    expect(() => manager.retryIntent(orderA)).toThrow(/review/i);
    expect(() => manager.submitNewIntent(orderA, lines, 'new intent')).toThrow(/review/i);
    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(send).toHaveBeenCalledTimes(2);
  });

  it('accepts the same registered operation UUID with different casing', async () => {
    stubRandomUUID(keyA);
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockResolvedValueOnce(pending(operationWithLetters))
      .mockResolvedValueOnce(confirmed(operationWithLetters.toUpperCase()));
    const manager = createOrderCancellationIntentManager(send);

    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);
    const state = await manager.retryIntent(orderA);

    expect(state.phase).toBe('confirmed');
    expect(state.operationId).toBe(operationWithLetters);
    expect(state.result?.operationId).toBe(operationWithLetters.toUpperCase());
  });

  it('retains the registered operation when a pending retry loses its response', async () => {
    const randomUUID = stubRandomUUID(keyA);
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockResolvedValueOnce(pending())
      .mockRejectedValueOnce(new Error('retry response lost'))
      .mockResolvedValueOnce(confirmed());
    const manager = createOrderCancellationIntentManager(send);
    const lines = [{ orderLineId: lineA, quantity: 1 }];

    const firstState = await manager.submitNewIntent(orderA, lines, 'operator request');
    expect(firstState.phase).toBe('restock_pending');
    expect(firstState.operationId).toBe(operationA);
    expect(firstState.cancellationApplied).toBe(true);
    expect(() => manager.submitNewIntent(orderA, lines, 'fresh key')).toThrow(/previous cancellation intent/i);

    const lostRetry = await manager.retryIntent(orderA);
    expect(lostRetry.phase).toBe('outcome_unknown');
    expect(lostRetry.operationId).toBe(operationA);
    expect(lostRetry.cancellationApplied).toBe(true);
    expect(lostRetry.restockConfirmed).toBe(false);
    expect(lostRetry.result?.code).toBe('restock_pending');

    const confirmedState = await manager.retryIntent(orderA);
    expect(confirmedState.phase).toBe('confirmed');
    expect(confirmedState.operationId).toBe(operationA);
    expect(send).toHaveBeenCalledTimes(3);
    const requests = send.mock.calls.map(([request]) => JSON.stringify(request));
    expect(requests[1]).toBe(requests[0]);
    expect(requests[2]).toBe(requests[0]);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('keeps a blocked cancellation registered and does not authorize a fresh key or retry', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const send = vi.fn<SendOrderCancellationIntent>().mockResolvedValue(blocked());
    const manager = createOrderCancellationIntentManager(send);

    const state = await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);
    expect(state.phase).toBe('restock_blocked');
    expect(state.operationId).toBe(operationA);
    expect(state.cancellationApplied).toBe(true);
    expect(state.restockConfirmed).toBe(false);
    expect(() => manager.retryIntent(orderA)).toThrow(/only an uncertain or restock-pending/i);
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null))
      .toThrow(/previous cancellation intent/i);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('distinguishes conflict from prior registration and preserves a known operation id', async () => {
    const randomUUID = stubRandomUUID(keyA);
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockResolvedValueOnce(pending())
      .mockResolvedValueOnce(conflict());
    const manager = createOrderCancellationIntentManager(send);

    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);
    const state = await manager.retryIntent(orderA);

    expect(state.phase).toBe('idempotency_conflict');
    expect(state.result?.code).toBe('idempotency_conflict');
    expect(state.operationId).toBe(operationA);
    expect(state.cancellationApplied).toBe(true);
    expect(state.restockConfirmed).toBe(false);
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 2 }], null))
      .toThrow(/previous cancellation intent/i);
    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(send).toHaveBeenCalledTimes(2);
  });

  it('keeps prior cancellation state unknown when an idempotency conflict has no operation id', async () => {
    stubRandomUUID(keyA);
    const send = vi.fn<SendOrderCancellationIntent>().mockResolvedValue(conflict());
    const manager = createOrderCancellationIntentManager(send);

    const state = await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);

    expect(state.phase).toBe('idempotency_conflict');
    expect(state.operationId).toBeNull();
    expect(state.result).toMatchObject({ code: 'idempotency_conflict', cancellationApplied: false });
    expect(state.cancellationApplied).toBeNull();
    expect(state.restockConfirmed).toBeNull();
  });

  it('creates a fresh key for a deliberate cancellation after the previous one is confirmed', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockResolvedValueOnce(confirmed())
      .mockResolvedValueOnce(confirmed('66666666-6666-4666-8666-666666666666'));
    const manager = createOrderCancellationIntentManager(send);
    const lines = [{ orderLineId: lineA, quantity: 1 }];

    await manager.submitNewIntent(orderA, lines, 'operator request');
    const second = await manager.submitNewIntent(orderA, lines, 'operator request');

    expect(send).toHaveBeenCalledTimes(2);
    expect(send.mock.calls[0][0].idempotencyKey).toBe(keyA);
    expect(send.mock.calls[1][0].idempotencyKey).toBe(keyB);
    expect(send.mock.calls[1][0].lines).toEqual(send.mock.calls[0][0].lines);
    expect(second.phase).toBe('confirmed');
    expect(randomUUID).toHaveBeenCalledTimes(2);
  });

  it('keeps intents for different orders separate', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const firstAttempt = deferred<CancelOrderLinesV2Result>();
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockReturnValueOnce(firstAttempt.promise)
      .mockResolvedValueOnce(confirmed('77777777-7777-4777-8777-777777777777'));
    const manager = createOrderCancellationIntentManager(send);

    const first = manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);
    await Promise.resolve();
    const second = await manager.submitNewIntent(orderB, [{ orderLineId: lineB, quantity: 2 }], 'order B');
    expect(second.phase).toBe('confirmed');
    expect(manager.getState(orderA)?.phase).toBe('sending');
    expect(manager.getState(orderB)?.request.idempotencyKey).toBe(keyB);
    expect(send).toHaveBeenCalledTimes(2);

    firstAttempt.reject(new Error('order A response lost'));
    const firstState = await first;
    expect(firstState.phase).toBe('outcome_unknown');
    expect(firstState.request.orderId).toBe(orderA);
    expect(manager.getState(orderB)?.phase).toBe('confirmed');
    expect(randomUUID).toHaveBeenCalledTimes(2);
  });

  it('does not send when crypto.randomUUID is unavailable or returns an invalid UUID', () => {
    const send = vi.fn<SendOrderCancellationIntent>().mockResolvedValue(confirmed());
    const missingCryptoManager = createOrderCancellationIntentManager(send);
    vi.stubGlobal('crypto', undefined as unknown as Crypto);

    expect(() => missingCryptoManager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null))
      .toThrow(/crypto\.randomUUID is required/i);
    expect(send).not.toHaveBeenCalled();
    expect(missingCryptoManager.getState(orderA)).toBeUndefined();

    stubRandomUUID('00000000-0000-0000-0000-000000000000');
    const invalidKeyManager = createOrderCancellationIntentManager(send);
    expect(() => invalidKeyManager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null))
      .toThrow(/nonzero UUID/i);
    expect(send).not.toHaveBeenCalled();
  });
});
