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
  const requestLines = Object.freeze(lines.map(line => Object.freeze({ ...line })));
  return Object.freeze({
    orderId,
    lines: requestLines,
    reason: reason ?? null,
    idempotencyKey
  });
}

/** Keeps one in-memory intent per order for the lifetime of this operator's manager instance. */
export function createOrderCancellationIntentManager(send: SendOrderCancellationIntent) {
  const intents = new Map<string, IntentRecord>();

  function getState(orderId: string): OrderCancellationIntentState | undefined {
    const record = intents.get(orderId);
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
        record.result = result;
        record.error = undefined;

        switch (result.code) {
          case 'confirmed':
            record.phase = 'confirmed';
            record.operationId = result.operationId;
            break;
          case 'restock_pending':
            record.phase = 'restock_pending';
            record.operationId = result.operationId;
            break;
          case 'restock_blocked':
            record.phase = 'restock_blocked';
            record.operationId = result.operationId;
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
    const existing = intents.get(orderId);
    if (existing?.phase === 'sending' && existing.inFlight) return existing.inFlight;
    if (existing && existing.phase !== 'confirmed')
      throw new Error('The previous cancellation intent must be resolved before starting another.');

    const request = createRequest(orderId, lines, reason, createIntentKey());
    const record: IntentRecord = {
      phase: 'sending',
      request,
      operationId: null
    };
    intents.set(orderId, record);
    return dispatch(record);
  }

  function retryIntent(orderId: string): Promise<OrderCancellationIntentState> {
    const record = intents.get(orderId);
    if (!record) throw new Error('There is no cancellation intent to retry.');
    if (record.phase === 'sending' && record.inFlight) return record.inFlight;
    if (record.phase !== 'outcome_unknown' && record.phase !== 'restock_pending')
      throw new Error('Only an uncertain or restock-pending cancellation intent can be retried.');

    return dispatch(record);
  }

  return Object.freeze({ getState, submitNewIntent, retryIntent });
}
