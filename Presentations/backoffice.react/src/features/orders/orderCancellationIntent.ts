import type {
  CancelOrderLineV2Input,
  CancelOrderLinesV2Result
} from '../../api/resources/orders/actions/cancelOrderLinesV2';
import type { CancellationReceiptLookupResult } from '../../api/resources/orders/actions/getCancellationReceipt';

export interface OrderCancellationIntentRequest {
  readonly orderId: string;
  readonly lines: readonly Readonly<CancelOrderLineV2Input>[];
  readonly reason: string | null;
  readonly idempotencyKey: string;
}

export type OrderCancellationIntentPhase =
  | 'sending'
  | 'outcome_unknown'
  | 'restock_pending'
  | 'restock_blocked'
  | 'idempotency_conflict'
  | 'needs_review'
  | 'confirmed';

export interface OrderCancellationIntentState {
  readonly phase: OrderCancellationIntentPhase;
  readonly request: OrderCancellationIntentRequest;
  readonly operationId: string | null;
  readonly expectedOperationId: string | null;
  readonly cancellationApplied: boolean | null;
  readonly restockConfirmed: boolean | null;
  readonly result?: CancelOrderLinesV2Result;
  readonly error?: unknown;
  readonly receiptObservations: readonly CancellationReceiptLookupResult[];
}

export type SendOrderCancellationIntent = (
  request: OrderCancellationIntentRequest
) => Promise<CancelOrderLinesV2Result>;

export type InspectOrderCancellationReceipt = (
  orderId: string,
  requestKey: string,
  expectedOperationId?: string
) => Promise<CancellationReceiptLookupResult>;

interface IntentRecord {
  phase: OrderCancellationIntentPhase;
  request: OrderCancellationIntentRequest;
  operationId: string | null;
  expectedOperationId: string | null;
  result?: CancelOrderLinesV2Result;
  error?: unknown;
  inFlight?: Promise<OrderCancellationIntentState>;
  receiptObservations: readonly CancellationReceiptLookupResult[];
  receiptInFlight?: Promise<CancellationReceiptLookupResult | undefined>;
}

const uuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function normalizeUuid(value: string): string | null {
  return uuidPattern.test(value) ? value.toLowerCase() : null;
}

function isNonzeroUuid(value: unknown): value is string {
  return typeof value === 'string'
    && normalizeUuid(value) !== null
    && !/^0{8}-0{4}-0{4}-0{4}-0{12}$/i.test(value);
}

function createIntentKey(): string {
  const cryptoApi = globalThis.crypto;
  if (!cryptoApi || typeof cryptoApi.randomUUID !== 'function')
    throw new Error('crypto.randomUUID is required before sending a cancellation request.');

  const key = cryptoApi.randomUUID();
  if (!uuidPattern.test(key) || /^0{8}-0{4}-0{4}-0{4}-0{12}$/i.test(key))
    throw new Error('crypto.randomUUID did not return a nonzero UUID.');

  return key;
}

function createRequest(
  orderId: string,
  lines: readonly CancelOrderLineV2Input[],
  reason: string | null | undefined,
  idempotencyKey: string
): OrderCancellationIntentRequest {
  const requestLines = Object.freeze(lines.map(line => Object.freeze({
    orderLineId: line.orderLineId,
    quantity: line.quantity
  })));
  return Object.freeze({
    orderId,
    lines: requestLines,
    reason: reason ?? null,
    idempotencyKey
  });
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function snapshotResult(value: unknown): CancelOrderLinesV2Result {
  if (!isRecord(value) || typeof value.code !== 'string')
    throw new TypeError('Invalid cancellation response.');

  if (value.code === 'idempotency_conflict') {
    if (value.operationId !== null || value.cancellationApplied !== false || value.restockConfirmed !== false)
      throw new TypeError('Invalid cancellation response.');

    return Object.freeze({
      code: 'idempotency_conflict',
      operationId: null,
      cancellationApplied: false,
      restockConfirmed: false
    });
  }

  if (!isNonzeroUuid(value.operationId)
      || value.cancellationApplied !== true
      || (value.status !== null && typeof value.status !== 'string')
      || (value.statusTitle !== null && typeof value.statusTitle !== 'string')
      || typeof value.canceledAmount !== 'number' || !Number.isFinite(value.canceledAmount)
      || typeof value.totalCanceledAmount !== 'number' || !Number.isFinite(value.totalCanceledAmount)
      || typeof value.restockedLines !== 'number' || !Number.isInteger(value.restockedLines))
    throw new TypeError('Invalid cancellation response.');

  const registered = {
    operationId: value.operationId,
    cancellationApplied: true as const,
    status: value.status,
    statusTitle: value.statusTitle,
    canceledAmount: value.canceledAmount,
    totalCanceledAmount: value.totalCanceledAmount,
    restockedLines: value.restockedLines
  };

  switch (value.code) {
    case 'confirmed':
      if (value.restockConfirmed !== true) throw new TypeError('Invalid cancellation response.');
      return Object.freeze({
        code: 'confirmed', ...registered, restockConfirmed: true
      });
    case 'restock_pending':
      if (value.restockConfirmed !== false || typeof value.retryInstruction !== 'string')
        throw new TypeError('Invalid cancellation response.');
      return Object.freeze({
        code: 'restock_pending', ...registered, restockConfirmed: false, retryInstruction: value.retryInstruction
      });
    case 'restock_blocked':
      if (value.restockConfirmed !== false) throw new TypeError('Invalid cancellation response.');
      return Object.freeze({
        code: 'restock_blocked', ...registered, restockConfirmed: false
      });
    default:
      throw new TypeError('Invalid cancellation response.');
  }
}

/** Keeps one in-memory intent per order for the lifetime of this operator's manager instance. */
export function createOrderCancellationIntentManager(
  send: SendOrderCancellationIntent,
  lookupReceipt?: InspectOrderCancellationReceipt
) {
  const intents = new Map<string, IntentRecord>();

  function getState(orderId: string): OrderCancellationIntentState | undefined {
    const identity = normalizeUuid(orderId);
    if (!identity) return undefined;

    const record = intents.get(identity);
    if (!record) return undefined;

    return Object.freeze({
      phase: record.phase,
      request: record.request,
      operationId: record.operationId,
      expectedOperationId: record.expectedOperationId,
      cancellationApplied: record.operationId !== null ? true : null,
      restockConfirmed: record.phase === 'confirmed'
        ? true
        : record.operationId !== null ? false : null,
      receiptObservations: record.receiptObservations,
      ...(record.result ? { result: record.result } : {}),
      ...(record.error !== undefined ? { error: record.error } : {})
    });
  }

  function snapshotReceiptObservation(
    observation: CancellationReceiptLookupResult,
    record: IntentRecord
  ): CancellationReceiptLookupResult {
    if (typeof observation !== 'object' || observation === null || Array.isArray(observation))
      throw new TypeError('Invalid receipt lookup result.');

    const value = observation as unknown as Record<string, unknown>;
    if (value.kind === 'receipt') {
      if (!isNonzeroUuid(value.operationId)
          || value.cancellationApplied !== true
          || (value.restockConfirmation !== 'confirmed' && value.restockConfirmation !== 'unconfirmed'))
        throw new TypeError('Invalid receipt lookup result.');

      if (record.expectedOperationId !== null
          && normalizeUuid(value.operationId) !== normalizeUuid(record.expectedOperationId))
        return Object.freeze({
          kind: 'needs_review',
          expectedOperationId: record.expectedOperationId,
          receivedOperationId: value.operationId
        });

      record.expectedOperationId ??= value.operationId;

      return Object.freeze({
        kind: 'receipt',
        operationId: value.operationId,
        cancellationApplied: true,
        restockConfirmation: value.restockConfirmation
      });
    }

    if (value.kind === 'not_found') return Object.freeze({ kind: 'not_found' });

    if (value.kind === 'needs_review') {
      const expectedOperationId = record.expectedOperationId;
      if (expectedOperationId === null
          || !isNonzeroUuid(value.expectedOperationId)
          || normalizeUuid(value.expectedOperationId) !== normalizeUuid(expectedOperationId)
          || !isNonzeroUuid(value.receivedOperationId)
          || normalizeUuid(value.receivedOperationId) === normalizeUuid(expectedOperationId))
        throw new TypeError('Invalid receipt lookup result.');

      return Object.freeze({
        kind: 'needs_review',
        expectedOperationId,
        receivedOperationId: value.receivedOperationId
      });
    }

    throw new TypeError('Invalid receipt lookup result.');
  }

  function hasConfirmedReceipt(record: IntentRecord): boolean {
    return record.receiptObservations.some(observation =>
      observation.kind === 'receipt' && observation.restockConfirmation === 'confirmed'
    );
  }

  function inspectReceipt(orderId: string): Promise<CancellationReceiptLookupResult | undefined> {
    const identity = normalizeUuid(orderId);
    if (!identity) return Promise.resolve(undefined);

    const record = intents.get(identity);
    if (!record) return Promise.resolve(undefined);
    if (record.receiptInFlight) return record.receiptInFlight;
    if (record.inFlight
        || (record.phase !== 'outcome_unknown' && record.phase !== 'restock_pending')
        || !lookupReceipt)
      return Promise.resolve(undefined);

    const inFlight = Promise.resolve()
      .then(() => lookupReceipt(
        record.request.orderId,
        record.request.idempotencyKey,
        record.expectedOperationId ?? undefined
      ))
      .then(result => {
        const observation = snapshotReceiptObservation(result, record);
        record.receiptObservations = Object.freeze([...record.receiptObservations, observation]);
        if (observation.kind === 'needs_review') record.phase = 'needs_review';
        return observation;
      })
      .finally(() => {
        record.receiptInFlight = undefined;
      });

    record.receiptInFlight = inFlight;
    return inFlight;
  }

  function dispatch(record: IntentRecord): Promise<OrderCancellationIntentState> {
    record.phase = 'sending';
    record.error = undefined;

    const inFlight = Promise.resolve()
      .then(() => send(record.request))
      .then(result => {
        const snapshot = snapshotResult(result);

        if (snapshot.code !== 'idempotency_conflict') {
          if (record.expectedOperationId !== null
              && normalizeUuid(snapshot.operationId) !== normalizeUuid(record.expectedOperationId)) {
            record.phase = 'needs_review';
            record.error = new Error('The cancellation response has a different operation id and needs review.');
            return getState(record.request.orderId)!;
          }

          record.expectedOperationId ??= snapshot.operationId;
        }

        record.result = snapshot;
        record.error = undefined;

        switch (snapshot.code) {
          case 'confirmed':
            record.phase = 'confirmed';
            record.operationId ??= snapshot.operationId;
            break;
          case 'restock_pending':
            record.phase = 'restock_pending';
            record.operationId ??= snapshot.operationId;
            break;
          case 'restock_blocked':
            record.phase = 'restock_blocked';
            record.operationId ??= snapshot.operationId;
            break;
          case 'idempotency_conflict':
            record.phase = 'idempotency_conflict';
            break;
        }

        return getState(record.request.orderId)!;
      })
      .catch(error => {
        record.phase = 'outcome_unknown';
        record.error = error;
        return getState(record.request.orderId)!;
      })
      .finally(() => {
        record.inFlight = undefined;
      });

    record.inFlight = inFlight;
    return inFlight;
  }

  function submitNewIntent(
    orderId: string,
    lines: readonly CancelOrderLineV2Input[],
    reason: string | null | undefined
  ): Promise<OrderCancellationIntentState> {
    const identity = normalizeUuid(orderId);
    if (!identity) throw new Error('Order ID must be a dashed UUID.');

    const existing = intents.get(identity);
    if (existing?.receiptInFlight)
      throw new Error('A cancellation receipt inspection is in progress for this order.');
    if (existing?.phase === 'sending' && existing.inFlight) return existing.inFlight;
    if (existing?.phase === 'needs_review')
      throw new Error('The cancellation intent needs review before it can continue.');
    if (existing && existing.phase !== 'confirmed')
      throw new Error('The previous cancellation intent must be resolved before starting another.');

    const request = createRequest(orderId, lines, reason, createIntentKey());
    const record: IntentRecord = {
      phase: 'sending',
      request,
      operationId: null,
      expectedOperationId: null,
      receiptObservations: Object.freeze([])
    };
    intents.set(identity, record);
    return dispatch(record);
  }

  function retryIntent(orderId: string): Promise<OrderCancellationIntentState> {
    const identity = normalizeUuid(orderId);
    if (!identity) throw new Error('There is no cancellation intent to retry.');

    const record = intents.get(identity);
    if (!record) throw new Error('There is no cancellation intent to retry.');
    if (record.receiptInFlight)
      throw new Error('A cancellation receipt inspection is in progress for this order.');
    if (record.phase === 'sending' && record.inFlight) return record.inFlight;
    if (record.phase === 'needs_review')
      throw new Error('The cancellation intent needs review before it can be retried.');
    if (hasConfirmedReceipt(record))
      throw new Error('The cancellation receipt confirms restock; this intent cannot be retried.');
    if (record.phase !== 'outcome_unknown' && record.phase !== 'restock_pending')
      throw new Error('Only an uncertain or restock-pending cancellation intent can be retried.');

    return dispatch(record);
  }

  return Object.freeze({ getState, submitNewIntent, retryIntent, inspectReceipt });
}
