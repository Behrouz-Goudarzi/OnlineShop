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
const differentOperationWithLetters = '0123abcd-4567-489a-8bcd-0123456789ac';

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

  it('treats a confirmed response with contradictory flags as unknown without registering it', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const contradictory = {
      ...confirmed(operationWithLetters),
      cancellationApplied: false,
      restockConfirmed: false
    } as unknown as CancelOrderLinesV2Result;
    const send = vi.fn<SendOrderCancellationIntent>().mockResolvedValue(contradictory);
    const manager = createOrderCancellationIntentManager(send);

    const state = await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);

    expect(state.phase).toBe('outcome_unknown');
    expect(state.error).toBeInstanceOf(TypeError);
    expect(state.operationId).toBeNull();
    expect(state.expectedOperationId).toBeNull();
    expect(state.result).toBeUndefined();
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineB, quantity: 1 }], 'new'))
      .toThrow(/previous cancellation intent/i);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('treats an unknown send result as TypeError and does not register its operation id', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const unknown = { ...confirmed(operationWithLetters), code: 'unexpected' } as unknown as CancelOrderLinesV2Result;
    const send = vi.fn<SendOrderCancellationIntent>().mockResolvedValue(unknown);
    const manager = createOrderCancellationIntentManager(send);

    const state = await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);

    expect(state.phase).toBe('outcome_unknown');
    expect(state.error).toBeInstanceOf(TypeError);
    expect(state.operationId).toBeNull();
    expect(state.expectedOperationId).toBeNull();
    expect(state.result).toBeUndefined();
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it.each([
    ['a zero operation UUID', {
      ...confirmed(), operationId: '00000000-0000-0000-0000-000000000000'
    }],
    ['an incomplete pending result', {
      ...pending(), retryInstruction: undefined
    }],
    ['a contradictory idempotency conflict', {
      code: 'idempotency_conflict', operationId: operationWithLetters, cancellationApplied: false, restockConfirmed: false
    }]
  ])('rejects %s as an unknown send outcome without registering fields', async (_label, invalid) => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockResolvedValue(invalid as unknown as CancelOrderLinesV2Result);
    const manager = createOrderCancellationIntentManager(send);

    const state = await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);

    expect(state.phase).toBe('outcome_unknown');
    expect(state.error).toBeInstanceOf(TypeError);
    expect(state.operationId).toBeNull();
    expect(state.expectedOperationId).toBeNull();
    expect(state.result).toBeUndefined();
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineB, quantity: 1 }], 'new'))
      .toThrow(/previous cancellation intent/i);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('preserves a pending operation and request when an explicit retry returns an invalid response for another id', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockResolvedValueOnce(pending(operationA))
      .mockResolvedValueOnce({
        ...pending(differentOperationWithLetters),
        retryInstruction: undefined
      } as unknown as CancelOrderLinesV2Result);
    const lookup = vi.fn().mockResolvedValue({ kind: 'not_found' as const });
    const manager = createOrderCancellationIntentManager(send, lookup);
    const lines = [{ orderLineId: lineA, quantity: 2 }];

    const initial = await manager.submitNewIntent(orderA, lines, 'original reason');
    await manager.inspectReceipt(orderA);
    const request = send.mock.calls[0][0];
    const retried = await manager.retryIntent(orderA);

    expect(initial.phase).toBe('restock_pending');
    expect(retried.phase).toBe('outcome_unknown');
    expect(retried.error).toBeInstanceOf(TypeError);
    expect(retried.operationId).toBe(operationA);
    expect(retried.expectedOperationId).toBe(operationA);
    expect(retried.result).toEqual(initial.result);
    expect(retried.receiptObservations).toEqual([{ kind: 'not_found' }]);
    expect(send).toHaveBeenCalledTimes(2);
    expect(send.mock.calls[1][0]).toBe(request);
    expect(request).toEqual({
      orderId: orderA,
      lines: [{ orderLineId: lineA, quantity: 2 }],
      reason: 'original reason',
      idempotencyKey: keyA
    });
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineB, quantity: 1 }], 'new'))
      .toThrow(/previous cancellation intent/i);
    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(send).toHaveBeenCalledTimes(2);
  });

  it.each([
    ['a receipt with a zero operation id', {
      kind: 'receipt', operationId: '00000000-0000-0000-0000-000000000000', cancellationApplied: true, restockConfirmation: 'confirmed'
    }],
    ['a receipt with a malformed operation id', {
      kind: 'receipt', operationId: 'operation-a', cancellationApplied: true, restockConfirmation: 'confirmed'
    }],
    ['a receipt that says cancellation was not applied', {
      kind: 'receipt', operationId: operationWithLetters, cancellationApplied: false, restockConfirmation: 'confirmed'
    }],
    ['a receipt with an unknown restock confirmation', {
      kind: 'receipt', operationId: operationWithLetters, cancellationApplied: true, restockConfirmation: 'pending'
    }],
    ['an unknown lookup kind', { kind: 'unexpected' }],
    ['needs_review without an operation id already pinned by this intent', {
      kind: 'needs_review', expectedOperationId: operationWithLetters, receivedOperationId: differentOperationWithLetters
    }],
    ['needs_review with an expected id that differs from the pinned id', {
      kind: 'needs_review', expectedOperationId: operationA, receivedOperationId: differentOperationWithLetters
    }],
    ['needs_review with the received id equal to the pinned id', {
      kind: 'needs_review', expectedOperationId: operationWithLetters, receivedOperationId: operationWithLetters
    }],
    ['needs_review with the received id equal except for casing', {
      kind: 'needs_review', expectedOperationId: operationWithLetters, receivedOperationId: operationWithLetters.toUpperCase()
    }],
    ['needs_review with a zero received id', {
      kind: 'needs_review', expectedOperationId: operationWithLetters, receivedOperationId: '00000000-0000-0000-0000-000000000000'
    }]
  ])('rejects %s without changing intent evidence and permits a later explicit valid lookup', async (_label, invalidResult) => {
    const randomUUID = stubRandomUUID(keyA);
    const sendFailure = new Error('send response lost');
    const send = vi.fn<SendOrderCancellationIntent>().mockRejectedValue(sendFailure);
    const lookup = vi.fn()
      .mockResolvedValueOnce({ kind: 'not_found' as const })
      .mockResolvedValueOnce(invalidResult as unknown as { kind: 'not_found' })
      .mockResolvedValueOnce({
        kind: 'receipt' as const,
        operationId: operationWithLetters,
        cancellationApplied: true as const,
        restockConfirmation: 'unconfirmed' as const
      });
    const manager = createOrderCancellationIntentManager(send, lookup);

    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], 'saved reason');
    await manager.inspectReceipt(orderA);
    const beforeInvalidLookup = manager.getState(orderA)!;

    await expect(manager.inspectReceipt(orderA)).rejects.toBeInstanceOf(TypeError);

    const afterInvalidLookup = manager.getState(orderA)!;
    expect({
      phase: afterInvalidLookup.phase,
      operationId: afterInvalidLookup.operationId,
      expectedOperationId: afterInvalidLookup.expectedOperationId,
      cancellationApplied: afterInvalidLookup.cancellationApplied,
      restockConfirmed: afterInvalidLookup.restockConfirmed,
      result: afterInvalidLookup.result,
      error: afterInvalidLookup.error,
      receiptObservations: afterInvalidLookup.receiptObservations
    }).toEqual({
      phase: beforeInvalidLookup.phase,
      operationId: beforeInvalidLookup.operationId,
      expectedOperationId: beforeInvalidLookup.expectedOperationId,
      cancellationApplied: beforeInvalidLookup.cancellationApplied,
      restockConfirmed: beforeInvalidLookup.restockConfirmed,
      result: beforeInvalidLookup.result,
      error: beforeInvalidLookup.error,
      receiptObservations: beforeInvalidLookup.receiptObservations
    });

    await expect(manager.inspectReceipt(orderA)).resolves.toEqual({
      kind: 'receipt',
      operationId: operationWithLetters,
      cancellationApplied: true,
      restockConfirmation: 'unconfirmed'
    });
    expect(manager.getState(orderA)).toMatchObject({
      phase: 'outcome_unknown',
      operationId: null,
      expectedOperationId: operationWithLetters,
      error: sendFailure,
      receiptObservations: [
        { kind: 'not_found' },
        { kind: 'receipt', operationId: operationWithLetters, cancellationApplied: true, restockConfirmation: 'unconfirmed' }
      ]
    });
    expect(lookup).toHaveBeenCalledTimes(3);
    expect(lookup.mock.calls.every(([id, requestKey]) => id === orderA && requestKey === keyA)).toBe(true);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('accepts needs_review only against the operation id already pinned by this intent', async () => {
    const randomUUID = stubRandomUUID(keyA);
    const send = vi.fn<SendOrderCancellationIntent>().mockRejectedValue(new Error('send response lost'));
    const lookup = vi.fn()
      .mockResolvedValueOnce({
        kind: 'receipt' as const,
        operationId: operationWithLetters,
        cancellationApplied: true as const,
        restockConfirmation: 'unconfirmed' as const
      })
      .mockResolvedValueOnce({
        kind: 'needs_review' as const,
        expectedOperationId: operationWithLetters.toUpperCase(),
        receivedOperationId: differentOperationWithLetters.toUpperCase()
      });
    const manager = createOrderCancellationIntentManager(send, lookup);

    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);
    await manager.inspectReceipt(orderA);
    const mismatch = await manager.inspectReceipt(orderA);

    expect(mismatch).toEqual({
      kind: 'needs_review',
      expectedOperationId: operationWithLetters,
      receivedOperationId: differentOperationWithLetters.toUpperCase()
    });
    expect(manager.getState(orderA)).toMatchObject({
      phase: 'needs_review',
      operationId: null,
      expectedOperationId: operationWithLetters,
      receiptObservations: [
        { kind: 'receipt', operationId: operationWithLetters, cancellationApplied: true, restockConfirmation: 'unconfirmed' },
        { kind: 'needs_review', expectedOperationId: operationWithLetters, receivedOperationId: differentOperationWithLetters.toUpperCase() }
      ]
    });
    expect(() => manager.retryIntent(orderA)).toThrow(/review/i);
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineB, quantity: 1 }], null)).toThrow(/review/i);
    expect(lookup).toHaveBeenNthCalledWith(1, orderA, keyA, undefined);
    expect(lookup).toHaveBeenNthCalledWith(2, orderA, keyA, operationWithLetters);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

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

  it('inspects the original stored key after a lost first response without creating another intent', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const lostResponse = new Error('response lost');
    const send = vi.fn<SendOrderCancellationIntent>().mockRejectedValue(lostResponse);
    const lookup = vi.fn(async (_orderId: string, _requestKey: string, _expectedOperationId?: string) => ({
      kind: 'not_found' as const
    }));
    const manager = createOrderCancellationIntentManager(send, lookup);

    const uncertain = await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], 'form reason');
    expect(uncertain.phase).toBe('outcome_unknown');
    expect(uncertain.error).toBe(lostResponse);

    await expect(manager.inspectReceipt(orderA)).resolves.toEqual({ kind: 'not_found' });

    expect(lookup).toHaveBeenCalledTimes(1);
    expect(lookup).toHaveBeenCalledWith(orderA, keyA, undefined);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(manager.getState(orderA)?.error).toBe(lostResponse);
    expect(manager.getState(orderA)?.receiptObservations).toEqual([{ kind: 'not_found' }]);
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineB, quantity: 2 }], 'replacement'))
      .toThrow(/previous cancellation intent/i);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('passes a known pending operation id and records an unconfirmed receipt without automatically retrying', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const send = vi.fn<SendOrderCancellationIntent>().mockResolvedValue(pending(operationA));
    const lookup = vi.fn(async () => ({
      kind: 'receipt' as const,
      operationId: operationA,
      cancellationApplied: true as const,
      restockConfirmation: 'unconfirmed' as const
    }));
    const manager = createOrderCancellationIntentManager(send, lookup);

    const pendingState = await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], 'saved');
    const observation = await manager.inspectReceipt(orderA);
    const observedState = manager.getState(orderA)!;

    expect(lookup).toHaveBeenCalledExactlyOnceWith(orderA, keyA, operationA);
    expect(observation).toEqual({
      kind: 'receipt', operationId: operationA, cancellationApplied: true, restockConfirmation: 'unconfirmed'
    });
    expect(Object.isFrozen(observation)).toBe(true);
    expect(Object.isFrozen(observedState.receiptObservations)).toBe(true);
    expect(observedState.phase).toBe(pendingState.phase);
    expect(observedState.result).toEqual(pendingState.result);
    expect(observedState.operationId).toBe(operationA);
    expect(observedState.restockConfirmed).toBe(false);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);

    await manager.retryIntent(orderA);
    expect(send).toHaveBeenCalledTimes(2);
    expect(send.mock.calls[1][0].idempotencyKey).toBe(keyA);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('keeps a confirmed receipt as evidence, blocking retry without unlocking a new cancellation', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const send = vi.fn<SendOrderCancellationIntent>().mockResolvedValue(pending(operationA));
    const lookup = vi.fn(async () => ({
      kind: 'receipt' as const,
      operationId: operationA,
      cancellationApplied: true as const,
      restockConfirmation: 'confirmed' as const
    }));
    const manager = createOrderCancellationIntentManager(send, lookup);

    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);
    await manager.inspectReceipt(orderA);

    const state = manager.getState(orderA)!;
    expect(state.phase).toBe('restock_pending');
    expect(state.result).toMatchObject({ code: 'restock_pending', operationId: operationA, restockConfirmed: false });
    expect(state.receiptObservations).toEqual([{
      kind: 'receipt', operationId: operationA, cancellationApplied: true, restockConfirmation: 'confirmed'
    }]);
    expect(() => manager.retryIntent(orderA)).toThrow(/receipt confirms.*cannot be retried/i);
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineB, quantity: 4 }], 'replacement'))
      .toThrow(/previous cancellation intent/i);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('moves a receipt operation mismatch to needs_review and preserves the original id', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const send = vi.fn<SendOrderCancellationIntent>().mockResolvedValue(pending(operationA));
    const lookup = vi.fn(async () => ({
      kind: 'receipt' as const,
      operationId: operationWithLetters,
      cancellationApplied: true as const,
      restockConfirmation: 'unconfirmed' as const
    }));
    const manager = createOrderCancellationIntentManager(send, lookup);

    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);
    await manager.inspectReceipt(orderA);

    const state = manager.getState(orderA)!;
    expect(state.phase).toBe('needs_review');
    expect(state.operationId).toBe(operationA);
    expect(state.expectedOperationId).toBe(operationA);
    expect(state.result).toMatchObject({ code: 'restock_pending', operationId: operationA });
    expect(state.receiptObservations).toEqual([{
      kind: 'needs_review', expectedOperationId: operationA, receivedOperationId: operationWithLetters
    }]);
    expect(() => manager.retryIntent(orderA)).toThrow(/review/i);
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineB, quantity: 1 }], null)).toThrow(/review/i);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('does not erase a not-found observation or prior POST facts when receipt lookup fails', async () => {
    const randomUUID = stubRandomUUID(keyA);
    const lostResponse = new Error('response lost');
    const lookupFailure = new Error('receipt lookup failed');
    const send = vi.fn<SendOrderCancellationIntent>().mockRejectedValue(lostResponse);
    const lookup = vi.fn()
      .mockResolvedValueOnce({ kind: 'not_found' as const })
      .mockRejectedValueOnce(lookupFailure);
    const manager = createOrderCancellationIntentManager(send, lookup);
    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);

    await manager.inspectReceipt(orderA);
    await expect(manager.inspectReceipt(orderA)).rejects.toBe(lookupFailure);

    const state = manager.getState(orderA)!;
    expect(state.phase).toBe('outcome_unknown');
    expect(state.error).toBe(lostResponse);
    expect(state.operationId).toBeNull();
    expect(state.receiptObservations).toEqual([{ kind: 'not_found' }]);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it.each([
    ['authentication', Object.assign(new Error('unauthorized'), { status: 401 })],
    ['network', new Error('network disconnected')],
    ['abort', new DOMException('aborted', 'AbortError')],
    ['malformed response', new TypeError('invalid receipt response')]
  ])('propagates %s lookup failure without changing the intent or its observations', async (_label, failure) => {
    const randomUUID = stubRandomUUID(keyA);
    const send = vi.fn<SendOrderCancellationIntent>().mockRejectedValue(new Error('original send lost'));
    const lookup = vi.fn(async () => { throw failure; });
    const manager = createOrderCancellationIntentManager(send, lookup);
    const initial = await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);

    await expect(manager.inspectReceipt(orderA)).rejects.toBe(failure);

    const state = manager.getState(orderA)!;
    expect(state.phase).toBe(initial.phase);
    expect(state.operationId).toBe(initial.operationId);
    expect(state.error).toBe(initial.error);
    expect(state.receiptObservations).toEqual([]);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineB, quantity: 2 }], 'replacement'))
      .toThrow(/previous cancellation intent/i);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('does no receipt lookup for a fresh manager, a missing record, or an ineligible phase', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const lookup = vi.fn(async () => ({ kind: 'not_found' as const }));
    const freshManager = createOrderCancellationIntentManager(vi.fn<SendOrderCancellationIntent>(), lookup);

    await expect(freshManager.inspectReceipt(orderA)).resolves.toBeUndefined();
    expect(lookup).not.toHaveBeenCalled();
    expect(randomUUID).not.toHaveBeenCalled();

    const sendingResult = deferred<CancelOrderLinesV2Result>();
    const sendingManager = createOrderCancellationIntentManager(
      vi.fn<SendOrderCancellationIntent>(() => sendingResult.promise), lookup
    );
    const sending = sendingManager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);
    expect(await sendingManager.inspectReceipt(orderA)).toBeUndefined();
    expect(lookup).not.toHaveBeenCalled();
    sendingResult.resolve(confirmed());
    await sending;

    await expect(sendingManager.inspectReceipt(orderA)).resolves.toBeUndefined();
    expect(lookup).not.toHaveBeenCalled();
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it.each([
    ['restock_blocked', blocked()],
    ['idempotency_conflict', conflict()]
  ] as const)('does not inspect a %s intent', async (_phase, result) => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const lookup = vi.fn(async () => ({ kind: 'not_found' as const }));
    const manager = createOrderCancellationIntentManager(
      vi.fn<SendOrderCancellationIntent>().mockResolvedValue(result), lookup
    );
    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);
    const keyCount = randomUUID.mock.calls.length;

    await expect(manager.inspectReceipt(orderA)).resolves.toBeUndefined();

    expect(lookup).not.toHaveBeenCalled();
    expect(randomUUID).toHaveBeenCalledTimes(keyCount);
  });

  it('does not inspect an intent already marked needs_review by the POST path', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const lookup = vi.fn(async () => ({ kind: 'not_found' as const }));
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockResolvedValueOnce(pending(operationA))
      .mockResolvedValueOnce(confirmed(operationWithLetters));
    const manager = createOrderCancellationIntentManager(send, lookup);
    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);
    await manager.retryIntent(orderA);
    const keyCount = randomUUID.mock.calls.length;

    await expect(manager.inspectReceipt(orderA)).resolves.toBeUndefined();

    expect(manager.getState(orderA)?.phase).toBe('needs_review');
    expect(lookup).not.toHaveBeenCalled();
    expect(randomUUID).toHaveBeenCalledTimes(keyCount);
  });

  it('shares overlapping lookups per order, rejects writes during lookup, and leaves another order independent', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const lookupResult = deferred<{ kind: 'receipt'; operationId: string; cancellationApplied: true; restockConfirmation: 'unconfirmed' }>();
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockRejectedValueOnce(new Error('order A response lost'))
      .mockResolvedValueOnce(confirmed(operationWithLetters));
    const lookup = vi.fn(() => lookupResult.promise);
    const manager = createOrderCancellationIntentManager(send, lookup);
    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);

    const firstInspection = manager.inspectReceipt(orderA);
    const secondInspection = manager.inspectReceipt(orderA);
    expect(secondInspection).toBe(firstInspection);
    await Promise.resolve();
    expect(lookup).toHaveBeenCalledTimes(1);
    expect(lookup).toHaveBeenCalledWith(orderA, keyA, undefined);

    expect(() => manager.retryIntent(orderA)).toThrow(/receipt inspection.*progress/i);
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineB, quantity: 2 }], null))
      .toThrow(/receipt inspection.*progress/i);
    const orderBState = await manager.submitNewIntent(orderB, [{ orderLineId: lineB, quantity: 3 }], 'order B');
    expect(orderBState.phase).toBe('confirmed');
    expect(orderBState.request.idempotencyKey).toBe(keyB);
    expect(manager.getState(orderA)?.phase).toBe('outcome_unknown');
    expect(manager.getState(orderB)?.receiptObservations).toEqual([]);
    expect(send).toHaveBeenCalledTimes(2);
    expect(randomUUID).toHaveBeenCalledTimes(2);

    lookupResult.resolve({
      kind: 'receipt', operationId: operationA, cancellationApplied: true, restockConfirmation: 'unconfirmed'
    });
    await expect(firstInspection).resolves.toMatchObject({ kind: 'receipt', operationId: operationA });
    expect(manager.getState(orderA)?.receiptObservations).toHaveLength(1);
    expect(manager.getState(orderB)?.receiptObservations).toEqual([]);
    expect(send).toHaveBeenCalledTimes(2);
  });

  it('pins the first receipt operation id and rejects a later receipt for another operation', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const send = vi.fn<SendOrderCancellationIntent>().mockRejectedValue(new Error('first response lost'));
    const lookup = vi.fn()
      .mockResolvedValueOnce({
        kind: 'receipt' as const,
        operationId: operationWithLetters,
        cancellationApplied: true as const,
        restockConfirmation: 'unconfirmed' as const
      })
      .mockResolvedValueOnce({
        kind: 'receipt' as const,
        operationId: differentOperationWithLetters,
        cancellationApplied: true as const,
        restockConfirmation: 'unconfirmed' as const
      });
    const manager = createOrderCancellationIntentManager(send, lookup);
    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);

    await expect(manager.inspectReceipt(orderA)).resolves.toMatchObject({
      kind: 'receipt', operationId: operationWithLetters
    });
    await expect(manager.inspectReceipt(orderA)).resolves.toEqual({
      kind: 'needs_review',
      expectedOperationId: operationWithLetters,
      receivedOperationId: differentOperationWithLetters
    });

    const state = manager.getState(orderA)!;
    expect(lookup).toHaveBeenNthCalledWith(1, orderA, keyA, undefined);
    expect(lookup).toHaveBeenNthCalledWith(2, orderA, keyA, operationWithLetters);
    expect(state.phase).toBe('needs_review');
    expect(state.expectedOperationId).toBe(operationWithLetters);
    expect(state.operationId).toBeNull();
    expect(state.receiptObservations).toEqual([
      { kind: 'receipt', operationId: operationWithLetters, cancellationApplied: true, restockConfirmation: 'unconfirmed' },
      { kind: 'needs_review', expectedOperationId: operationWithLetters, receivedOperationId: differentOperationWithLetters }
    ]);
    expect(() => manager.retryIntent(orderA)).toThrow(/review/i);
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineB, quantity: 3 }], 'new')).toThrow(/review/i);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('pins receipt identity across an explicit POST retry and rejects a different POST operation id', async () => {
    const randomUUID = stubRandomUUID(keyA, keyB);
    const send = vi.fn<SendOrderCancellationIntent>()
      .mockRejectedValueOnce(new Error('first response lost'))
      .mockResolvedValueOnce(confirmed(differentOperationWithLetters));
    const lookup = vi.fn(async () => ({
      kind: 'receipt' as const,
      operationId: operationWithLetters,
      cancellationApplied: true as const,
      restockConfirmation: 'unconfirmed' as const
    }));
    const manager = createOrderCancellationIntentManager(send, lookup);
    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], 'original');
    await manager.inspectReceipt(orderA);

    const mismatch = await manager.retryIntent(orderA);

    expect(mismatch.phase).toBe('needs_review');
    expect(mismatch.expectedOperationId).toBe(operationWithLetters);
    expect(mismatch.operationId).toBeNull();
    expect(mismatch.result).toBeUndefined();
    expect(mismatch.receiptObservations).toEqual([{
      kind: 'receipt', operationId: operationWithLetters, cancellationApplied: true, restockConfirmation: 'unconfirmed'
    }]);
    expect(lookup).toHaveBeenCalledWith(orderA, keyA, undefined);
    expect(send).toHaveBeenCalledTimes(2);
    expect(send.mock.calls[1][0]).toEqual(send.mock.calls[0][0]);
    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(() => manager.retryIntent(orderA)).toThrow(/review/i);
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineB, quantity: 1 }], 'new')).toThrow(/review/i);
    expect(send).toHaveBeenCalledTimes(2);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('accepts a case-only receipt match after the GET first pins the operation id', async () => {
    const randomUUID = stubRandomUUID(keyA);
    const send = vi.fn<SendOrderCancellationIntent>().mockRejectedValue(new Error('first response lost'));
    const lookup = vi.fn()
      .mockResolvedValueOnce({
        kind: 'receipt' as const,
        operationId: operationWithLetters,
        cancellationApplied: true as const,
        restockConfirmation: 'unconfirmed' as const
      })
      .mockResolvedValueOnce({
        kind: 'receipt' as const,
        operationId: operationWithLetters.toUpperCase(),
        cancellationApplied: true as const,
        restockConfirmation: 'unconfirmed' as const
      });
    const manager = createOrderCancellationIntentManager(send, lookup);
    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);

    await manager.inspectReceipt(orderA);
    await expect(manager.inspectReceipt(orderA)).resolves.toMatchObject({
      kind: 'receipt', operationId: operationWithLetters.toUpperCase()
    });

    const state = manager.getState(orderA)!;
    expect(lookup).toHaveBeenNthCalledWith(1, orderA, keyA, undefined);
    expect(lookup).toHaveBeenNthCalledWith(2, orderA, keyA, operationWithLetters);
    expect(state.phase).toBe('outcome_unknown');
    expect(state.expectedOperationId).toBe(operationWithLetters);
    expect(state.operationId).toBeNull();
    expect(state.receiptObservations).toHaveLength(2);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });

  it('retains a GET-pinned operation id through 404 and lookup failure before detecting a later mismatch', async () => {
    const randomUUID = stubRandomUUID(keyA);
    const lookupError = new Error('receipt read failed');
    const send = vi.fn<SendOrderCancellationIntent>().mockRejectedValue(new Error('first response lost'));
    const lookup = vi.fn()
      .mockResolvedValueOnce({
        kind: 'receipt' as const,
        operationId: operationWithLetters,
        cancellationApplied: true as const,
        restockConfirmation: 'unconfirmed' as const
      })
      .mockResolvedValueOnce({ kind: 'not_found' as const })
      .mockRejectedValueOnce(lookupError)
      .mockResolvedValueOnce({
        kind: 'receipt' as const,
        operationId: differentOperationWithLetters,
        cancellationApplied: true as const,
        restockConfirmation: 'unconfirmed' as const
      });
    const manager = createOrderCancellationIntentManager(send, lookup);
    await manager.submitNewIntent(orderA, [{ orderLineId: lineA, quantity: 1 }], null);

    await manager.inspectReceipt(orderA);
    await expect(manager.inspectReceipt(orderA)).resolves.toEqual({ kind: 'not_found' });
    await expect(manager.inspectReceipt(orderA)).rejects.toBe(lookupError);
    await expect(manager.inspectReceipt(orderA)).resolves.toEqual({
      kind: 'needs_review',
      expectedOperationId: operationWithLetters,
      receivedOperationId: differentOperationWithLetters
    });

    const state = manager.getState(orderA)!;
    expect(lookup).toHaveBeenNthCalledWith(1, orderA, keyA, undefined);
    expect(lookup.mock.calls.slice(1).every(([id, requestKey, expectedId]) =>
      id === orderA && requestKey === keyA && expectedId === operationWithLetters
    )).toBe(true);
    expect(state.phase).toBe('needs_review');
    expect(state.expectedOperationId).toBe(operationWithLetters);
    expect(state.operationId).toBeNull();
    expect(state.receiptObservations).toEqual([
      { kind: 'receipt', operationId: operationWithLetters, cancellationApplied: true, restockConfirmation: 'unconfirmed' },
      { kind: 'not_found' },
      { kind: 'needs_review', expectedOperationId: operationWithLetters, receivedOperationId: differentOperationWithLetters }
    ]);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
    expect(() => manager.retryIntent(orderA)).toThrow(/review/i);
    expect(() => manager.submitNewIntent(orderA, [{ orderLineId: lineB, quantity: 1 }], null)).toThrow(/review/i);
    expect(send).toHaveBeenCalledTimes(1);
    expect(randomUUID).toHaveBeenCalledTimes(1);
  });
});
