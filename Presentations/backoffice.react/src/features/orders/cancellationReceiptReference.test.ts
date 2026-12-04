import { afterEach, describe, expect, it, vi } from 'vitest';
import type { CancellationReceiptLookupResult } from '../../api/resources/orders/actions/getCancellationReceipt';
import {
  createCancellationReceiptReference,
  inspectCancellationReceiptReference,
  type CancellationReceiptReferenceContext,
  type LookupCancellationReceipt
} from './cancellationReceiptReference';

const apiBaseUrl = 'https://localhost:7126';
const orderId = '11111111-1111-4111-8111-111111111111';
const otherOrderId = 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa';
const requestKey = '22222222-2222-4222-8222-222222222222';
const operationId = 'abcdefab-cdef-4abc-8def-abcdefabcdef';
const otherOperationId = 'abcdefab-cdef-4abc-8def-abcdefabcdee';
const operatorId = 'abcdefab-cdef-4abc-8def-abcdefabcdef';
const differentOperatorId = 'abcdefab-cdef-4abc-8def-abcdefabcdee';

function reference(overrides: Record<string, unknown> = {}) {
  return createCancellationReceiptReference({
    apiBaseUrl,
    operatorId,
    orderId,
    idempotencyKey: requestKey,
    ...overrides
  } as Parameters<typeof createCancellationReceiptReference>[0]);
}

function context(overrides: Partial<CancellationReceiptReferenceContext> = {}): CancellationReceiptReferenceContext {
  return {
    apiBaseUrl,
    orderId,
    session: { status: 'authenticated', sessionIdentity: 'session-1', operatorId, impersonating: false },
    ...overrides
  };
}

function receipt(restockConfirmation: 'confirmed' | 'unconfirmed' = 'confirmed'): CancellationReceiptLookupResult {
  return { kind: 'receipt', operationId, cancellationApplied: true, restockConfirmation };
}

function getContext(value: CancellationReceiptReferenceContext) {
  return () => value;
}

describe('cancellation receipt reference', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('creates a frozen versioned reference with only receipt lookup fields', () => {
    const created = createCancellationReceiptReference({
      apiBaseUrl: `${apiBaseUrl}/`,
      operatorId,
      orderId,
      idempotencyKey: requestKey,
      expectedOperationId: operationId,
      reason: 'private reason',
      lines: [{ orderLineId: 'private line', quantity: 1 }],
      accessToken: 'private token'
    } as Parameters<typeof createCancellationReceiptReference>[0]);

    expect(created).toEqual({
      version: 1,
      apiBaseUrl: `${apiBaseUrl}/`,
      operatorId,
      orderId,
      idempotencyKey: requestKey,
      expectedOperationId: operationId
    });
    expect(Object.keys(created ?? {})).toEqual([
      'version', 'apiBaseUrl', 'operatorId', 'orderId', 'idempotencyKey', 'expectedOperationId'
    ]);
    expect(Object.isFrozen(created)).toBe(true);
  });

  it.each(['confirmed', 'unconfirmed'] as const)(
    'performs one lookup and returns the %s receipt as read-only evidence', async restockConfirmation => {
      const savedReference = reference({ expectedOperationId: operationId });
      const observation = receipt(restockConfirmation);
      const lookup = vi.fn<LookupCancellationReceipt>().mockResolvedValue(observation);
      const randomUUID = vi.fn(() => '33333333-3333-4333-8333-333333333333');
      const fetchMock = vi.fn();
      vi.stubGlobal('crypto', { randomUUID } as unknown as Crypto);
      vi.stubGlobal('fetch', fetchMock);

      await expect(inspectCancellationReceiptReference(
        savedReference,
        getContext(context()),
        lookup
      )).resolves.toEqual({ kind: 'observed', observation });

      expect(lookup).toHaveBeenCalledTimes(1);
      expect(lookup).toHaveBeenCalledWith(orderId, requestKey, operationId);
      expect(randomUUID).not.toHaveBeenCalled();
      expect(fetchMock).not.toHaveBeenCalled();
    }
  );

  it('treats UUID case variants and a trailing API-base slash as the same reference context', async () => {
    const savedReference = reference({ orderId: orderId.toUpperCase(), apiBaseUrl: `${apiBaseUrl}/` });
    const active = context({
      orderId: orderId.toLowerCase(),
      apiBaseUrl,
      session: {
        status: 'authenticated',
        sessionIdentity: 'session-1',
        operatorId: operatorId.toUpperCase(),
        impersonating: false
      }
    });
    const lookup = vi.fn<LookupCancellationReceipt>().mockResolvedValue(receipt());

    await expect(inspectCancellationReceiptReference(savedReference, getContext(active), lookup))
      .resolves.toMatchObject({ kind: 'observed', observation: { kind: 'receipt' } });
    expect(lookup).toHaveBeenCalledTimes(1);
    expect(lookup).toHaveBeenCalledWith(orderId.toUpperCase(), requestKey, undefined);
  });

  it('passes an absent expected operation id as absent', async () => {
    const lookup = vi.fn<LookupCancellationReceipt>().mockResolvedValue({ kind: 'not_found' });

    await expect(inspectCancellationReceiptReference(reference(), getContext(context()), lookup))
      .resolves.toEqual({ kind: 'observed', observation: { kind: 'not_found' } });
    expect(lookup).toHaveBeenCalledExactlyOnceWith(orderId, requestKey, undefined);
  });

  it.each([
    ['missing reference', undefined],
    ['unknown version', { version: 2, apiBaseUrl, operatorId, orderId, idempotencyKey: requestKey }],
    ['extra request data', { version: 1, apiBaseUrl, operatorId, orderId, idempotencyKey: requestKey, reason: 'secret' }],
    ['zero order id', { version: 1, apiBaseUrl, operatorId, orderId: '00000000-0000-0000-0000-000000000000', idempotencyKey: requestKey }],
    ['malformed key', { version: 1, apiBaseUrl, operatorId, orderId, idempotencyKey: 'bad-key' }],
    ['zero expected operation id', { version: 1, apiBaseUrl, operatorId, orderId, idempotencyKey: requestKey, expectedOperationId: '00000000-0000-0000-0000-000000000000' }],
    ['malformed operator id', { version: 1, apiBaseUrl, operatorId: 'operator-17', orderId, idempotencyKey: requestKey }],
    ['zero operator id', { version: 1, apiBaseUrl, operatorId: '00000000-0000-0000-0000-000000000000', orderId, idempotencyKey: requestKey }]
  ])('requires manual review and does not look up for a %s', async (_name, savedReference) => {
    const lookup = vi.fn<LookupCancellationReceipt>();
    const getCurrentContext = vi.fn(() => context());

    await expect(inspectCancellationReceiptReference(savedReference, getCurrentContext, lookup))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'invalid_reference' });
    expect(getCurrentContext).not.toHaveBeenCalled();
    expect(lookup).not.toHaveBeenCalled();
  });

  it.each([
    ['unknown session', { status: 'loading', sessionIdentity: null, operatorId, impersonating: false }],
    ['signed-out session', { status: 'anonymous', sessionIdentity: null, operatorId: null, impersonating: false }],
    ['impersonated session', { status: 'authenticated', sessionIdentity: 'session-1', operatorId, impersonating: true }],
    ['missing session identity', { status: 'authenticated', sessionIdentity: null, operatorId, impersonating: false }],
    ['missing operator identity', { status: 'authenticated', sessionIdentity: 'session-1', operatorId: null, impersonating: false }],
    ['malformed operator identity', { status: 'authenticated', sessionIdentity: 'session-1', operatorId: 'operator-17', impersonating: false }],
    ['zero operator identity', { status: 'authenticated', sessionIdentity: 'session-1', operatorId: '00000000-0000-0000-0000-000000000000', impersonating: false }]
  ])('requires manual review with an %s and performs no lookup', async (_name, session) => {
    const lookup = vi.fn<LookupCancellationReceipt>();
    const active = context({ session: session as CancellationReceiptReferenceContext['session'] });

    await expect(inspectCancellationReceiptReference(reference(), getContext(active), lookup))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'context_unavailable' });
    expect(lookup).not.toHaveBeenCalled();
  });

  it.each([
    ['a different order', context({ orderId: otherOrderId })],
    ['a different operator', context({ session: {
      status: 'authenticated', sessionIdentity: 'session-1', operatorId: differentOperatorId, impersonating: false
    } })],
    ['a different API origin', context({ apiBaseUrl: 'https://api.example.test' })],
    ['a different API base path', context({ apiBaseUrl: `${apiBaseUrl}/v2` })]
  ])('requires manual review for %s before lookup', async (_name, active) => {
    const lookup = vi.fn<LookupCancellationReceipt>();

    await expect(inspectCancellationReceiptReference(reference(), getContext(active), lookup))
      .resolves.toEqual({ kind: 'manual_review_required', reason: 'context_mismatch' });
    expect(lookup).not.toHaveBeenCalled();
  });

  it.each([
    ['order', (active: CancellationReceiptReferenceContext) => ({ ...active, orderId: otherOrderId })],
    ['API destination', (active: CancellationReceiptReferenceContext) => ({ ...active, apiBaseUrl: `${apiBaseUrl}/v2` })],
    ['session operator', (active: CancellationReceiptReferenceContext) => ({
      ...active,
      session: { ...active.session, operatorId: differentOperatorId }
    })],
    ['session identity', (active: CancellationReceiptReferenceContext) => ({
      ...active,
      session: { ...active.session, sessionIdentity: 'session-2' }
    })]
  ])('does not return an old receipt if the %s changes while lookup is pending', async (_name, changeContext) => {
    let active = context();
    let resolveLookup!: (value: CancellationReceiptLookupResult) => void;
    const lookup = vi.fn<LookupCancellationReceipt>(() => new Promise(resolve => { resolveLookup = resolve; }));
    const getCurrentContext = vi.fn(() => active);

    const inspection = inspectCancellationReceiptReference(reference(), getCurrentContext, lookup);
    await Promise.resolve();
    active = changeContext(active);
    resolveLookup(receipt());

    await expect(inspection).resolves.toEqual({
      kind: 'manual_review_required', reason: 'context_changed'
    });
    expect(getCurrentContext).toHaveBeenCalledTimes(2);
    expect(lookup).toHaveBeenCalledTimes(1);
  });

  it('preserves a receipt operation mismatch as review evidence', async () => {
    const mismatch: CancellationReceiptLookupResult = {
      kind: 'needs_review', expectedOperationId: operationId, receivedOperationId: otherOperationId
    };
    const lookup = vi.fn<LookupCancellationReceipt>().mockResolvedValue(mismatch);

    await expect(inspectCancellationReceiptReference(
      reference({ expectedOperationId: operationId }),
      getContext(context()),
      lookup
    )).resolves.toEqual({ kind: 'observed', observation: mismatch });
    expect(lookup).toHaveBeenCalledTimes(1);
  });

  it('keeps lookup failures as errors instead of converting them to not_found', async () => {
    const networkError = new TypeError('network unavailable');
    const lookup = vi.fn<LookupCancellationReceipt>().mockRejectedValue(networkError);
    const getCurrentContext = vi.fn(() => context());

    await expect(inspectCancellationReceiptReference(reference(), getCurrentContext, lookup))
      .rejects.toBe(networkError);
    expect(lookup).toHaveBeenCalledTimes(1);
    expect(getCurrentContext).toHaveBeenCalledTimes(2);
  });

  it.each([
    ['order', (active: CancellationReceiptReferenceContext) => ({ ...active, orderId: otherOrderId })],
    ['API destination', (active: CancellationReceiptReferenceContext) => ({ ...active, apiBaseUrl: `${apiBaseUrl}/v2` })],
    ['operator', (active: CancellationReceiptReferenceContext) => ({
      ...active,
      session: { ...active.session, operatorId: differentOperatorId }
    })],
    ['session identity', (active: CancellationReceiptReferenceContext) => ({
      ...active,
      session: { ...active.session, sessionIdentity: 'session-2' }
    })],
    ['authenticated session', (active: CancellationReceiptReferenceContext) => ({
      ...active,
      session: { status: 'anonymous' as const, sessionIdentity: null, operatorId: null, impersonating: false }
    })]
  ])('suppresses the lookup error when %s changes while the request is pending', async (_name, changeContext) => {
    let active = context();
    const networkError = new TypeError('old session detail must not escape');
    let rejectLookup!: (error: unknown) => void;
    let markStarted!: () => void;
    const started = new Promise<void>(resolve => { markStarted = resolve; });
    const lookup = vi.fn<LookupCancellationReceipt>(() => new Promise((_resolve, reject) => {
      rejectLookup = reject;
      markStarted();
    }));
    const getCurrentContext = vi.fn(() => active);

    const inspection = inspectCancellationReceiptReference(reference(), getCurrentContext, lookup);
    await started;
    active = changeContext(active);
    rejectLookup(networkError);

    await expect(inspection).resolves.toEqual({
      kind: 'manual_review_required', reason: 'context_changed'
    });
    expect(getCurrentContext).toHaveBeenCalledTimes(2);
    expect(lookup).toHaveBeenCalledTimes(1);
  });

  it('rejects an unknown lookup result instead of treating it as not_found', async () => {
    const lookup = vi.fn<LookupCancellationReceipt>().mockResolvedValue(
      { kind: 'unexpected' } as unknown as CancellationReceiptLookupResult
    );

    await expect(inspectCancellationReceiptReference(reference(), getContext(context()), lookup))
      .rejects.toThrow(/invalid receipt lookup result/i);
    expect(lookup).toHaveBeenCalledTimes(1);
  });
});
