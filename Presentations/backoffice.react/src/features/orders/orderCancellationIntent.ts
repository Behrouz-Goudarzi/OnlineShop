import type {
  CancelOrderLineV2Input,
  CancelOrderLinesV2Result
} from '../../api/resources/orders/actions/cancelOrderLinesV2';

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
  readonly cancellationApplied: boolean | null;
  readonly restockConfirmed: boolean | null;
  readonly result?: CancelOrderLinesV2Result;
  readonly error?: unknown;
}

export type SendOrderCancellationIntent = (
  request: OrderCancellationIntentRequest
) => Promise<CancelOrderLinesV2Result>;

interface IntentRecord {
  phase: OrderCancellationIntentPhase;
  request: OrderCancellationIntentRequest;
  operationId: string | null;
  result?: CancelOrderLinesV2Result;
  error?: unknown;
  inFlight?: Promise<OrderCancellationIntentState>;
}

const uuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function normalizeUuid(value: string): string | null {
  return uuidPattern.test(value) ? value.toLowerCase() : null;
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

function snapshotResult(result: CancelOrderLinesV2Result): CancelOrderLinesV2Result {
  switch (result.code) {
    case 'confirmed':
      return Object.freeze({
        code: result.code,
        operationId: result.operationId,
        cancellationApplied: result.cancellationApplied,
        restockConfirmed: result.restockConfirmed,
        status: result.status,
        statusTitle: result.statusTitle,
        canceledAmount: result.canceledAmount,
        totalCanceledAmount: result.totalCanceledAmount,
        restockedLines: result.restockedLines
      });
    case 'restock_pending':
      return Object.freeze({
        code: result.code,
        operationId: result.operationId,
        cancellationApplied: result.cancellationApplied,
        restockConfirmed: result.restockConfirmed,
        status: result.status,
        statusTitle: result.statusTitle,
        canceledAmount: result.canceledAmount,
        totalCanceledAmount: result.totalCanceledAmount,
        restockedLines: result.restockedLines,
        retryInstruction: result.retryInstruction
      });
    case 'restock_blocked':
      return Object.freeze({
        code: result.code,
        operationId: result.operationId,
        cancellationApplied: result.cancellationApplied,
        restockConfirmed: result.restockConfirmed,
        status: result.status,
        statusTitle: result.statusTitle,
        canceledAmount: result.canceledAmount,
        totalCanceledAmount: result.totalCanceledAmount,
        restockedLines: result.restockedLines
      });
    case 'idempotency_conflict':
      return Object.freeze({
        code: result.code,
        operationId: null,
        cancellationApplied: result.cancellationApplied,
        restockConfirmed: result.restockConfirmed
      });
  }
}

/** Keeps one in-memory intent per order for the lifetime of this operator's manager instance. */
export function createOrderCancellationIntentManager(send: SendOrderCancellationIntent) {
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
      cancellationApplied: record.operationId !== null ? true : null,
      restockConfirmed: record.phase === 'confirmed'
        ? true
        : record.operationId !== null ? false : null,
      ...(record.result ? { result: record.result } : {}),
      ...(record.error !== undefined ? { error: record.error } : {})
    });
  }

  function dispatch(record: IntentRecord): Promise<OrderCancellationIntentState> {
    record.phase = 'sending';
    record.error = undefined;

    const inFlight = Promise.resolve()
      .then(() => send(record.request))
      .then(result => {
        if (result.code !== 'idempotency_conflict' && record.operationId !== null
            && normalizeUuid(result.operationId) !== normalizeUuid(record.operationId)) {
          record.phase = 'needs_review';
          record.error = new Error('The cancellation response has a different operation id and needs review.');
          return getState(record.request.orderId)!;
        }

        record.result = snapshotResult(result);
        record.error = undefined;

        switch (result.code) {
          case 'confirmed':
            record.phase = 'confirmed';
            record.operationId ??= result.operationId;
            break;
          case 'restock_pending':
            record.phase = 'restock_pending';
            record.operationId ??= result.operationId;
            break;
          case 'restock_blocked':
            record.phase = 'restock_blocked';
            record.operationId ??= result.operationId;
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
    if (existing?.phase === 'sending' && existing.inFlight) return existing.inFlight;
    if (existing?.phase === 'needs_review')
      throw new Error('The cancellation intent needs review before it can continue.');
    if (existing && existing.phase !== 'confirmed')
      throw new Error('The previous cancellation intent must be resolved before starting another.');

    const request = createRequest(orderId, lines, reason, createIntentKey());
    const record: IntentRecord = {
      phase: 'sending',
      request,
      operationId: null
    };
    intents.set(identity, record);
    return dispatch(record);
  }

  function retryIntent(orderId: string): Promise<OrderCancellationIntentState> {
    const identity = normalizeUuid(orderId);
    if (!identity) throw new Error('There is no cancellation intent to retry.');

    const record = intents.get(identity);
    if (!record) throw new Error('There is no cancellation intent to retry.');
    if (record.phase === 'sending' && record.inFlight) return record.inFlight;
    if (record.phase === 'needs_review')
      throw new Error('The cancellation intent needs review before it can be retried.');
    if (record.phase !== 'outcome_unknown' && record.phase !== 'restock_pending')
      throw new Error('Only an uncertain or restock-pending cancellation intent can be retried.');

    return dispatch(record);
  }

  return Object.freeze({ getState, submitNewIntent, retryIntent });
}
