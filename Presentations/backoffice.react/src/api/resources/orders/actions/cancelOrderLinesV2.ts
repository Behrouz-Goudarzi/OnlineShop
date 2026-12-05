import { postOnceWithStatus, postWithStatus } from '../../../client';
import { isApiError } from '../../../errors';

export interface CancelOrderLineV2Input {
  orderLineId: string;
  quantity: number;
}

interface RegisteredCancellationResult {
  operationId: string;
  cancellationApplied: true;
  status: string | null;
  statusTitle: string | null;
  canceledAmount: number;
  totalCanceledAmount: number;
  restockedLines: number;
}

export type CancelOrderLinesV2Result =
  | (RegisteredCancellationResult & { code: 'confirmed'; restockConfirmed: true })
  | (RegisteredCancellationResult & {
      code: 'restock_pending';
      restockConfirmed: false;
      retryInstruction: string;
    })
  | (RegisteredCancellationResult & { code: 'restock_blocked'; restockConfirmed: false })
  | {
      code: 'idempotency_conflict';
      operationId: null;
      cancellationApplied: false;
      restockConfirmed: false;
    };

export type CancelOrderLinesV2SendMode = 'standard' | 'prepared';

const uuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function isNonEmptyUuid(value: unknown): value is string {
  return typeof value === 'string' && uuidPattern.test(value) && !/^0{8}-0{4}-0{4}-0{4}-0{12}$/i.test(value);
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function isRegisteredResult(value: Record<string, unknown>): value is Record<string, unknown> & RegisteredCancellationResult {
  return isNonEmptyUuid(value.operationId)
    && value.cancellationApplied === true
    && (value.status === null || typeof value.status === 'string')
    && (value.statusTitle === null || typeof value.statusTitle === 'string')
    && typeof value.canceledAmount === 'number' && Number.isFinite(value.canceledAmount)
    && typeof value.totalCanceledAmount === 'number' && Number.isFinite(value.totalCanceledAmount)
    && typeof value.restockedLines === 'number' && Number.isInteger(value.restockedLines);
}

function parseResult(value: unknown): CancelOrderLinesV2Result | undefined {
  if (!isRecord(value) || typeof value.code !== 'string') return undefined;

  if (value.code === 'idempotency_conflict'
      && value.operationId === null
      && value.cancellationApplied === false
      && value.restockConfirmed === false)
    return {
      code: 'idempotency_conflict',
      operationId: null,
      cancellationApplied: false,
      restockConfirmed: false
    };

  if (!isRegisteredResult(value)) return undefined;

  if (value.code === 'confirmed' && value.restockConfirmed === true)
    return { ...value, code: 'confirmed', restockConfirmed: true };

  if (value.code === 'restock_pending'
      && value.restockConfirmed === false
      && typeof value.retryInstruction === 'string')
    return { ...value, code: 'restock_pending', restockConfirmed: false } as CancelOrderLinesV2Result;

  if (value.code === 'restock_blocked' && value.restockConfirmed === false)
    return { ...value, code: 'restock_blocked', restockConfirmed: false };

  return undefined;
}

/**
 * POST /api/v2/orders/{id}/cancel-lines. The caller owns and must reuse the intent key after an
 * uncertain response; this function never creates a key, retries a transport failure, or falls back.
 */
export async function cancelOrderLinesV2(
  orderId: string,
  lines: readonly CancelOrderLineV2Input[],
  reason: string | null | undefined,
  idempotencyKey: string,
  sendMode: CancelOrderLinesV2SendMode = 'standard'
): Promise<CancelOrderLinesV2Result> {
  if (!isNonEmptyUuid(idempotencyKey))
    throw new TypeError('A nonempty UUID idempotency key is required.');

  const requestBody = {
    lines: lines.map(line => ({
      orderLineId: line.orderLineId,
      quantity: line.quantity
    })),
    reason: reason ?? null
  };

  try {
    const post = sendMode === 'prepared' ? postOnceWithStatus : postWithStatus;
    const response = await post<unknown>(
      `/api/v2/orders/${encodeURIComponent(orderId)}/cancel-lines`,
      requestBody,
      { auth: true, idempotencyKey }
    );
    const result = parseResult(response.data);
    if (response.status === 200 && result?.code === 'confirmed') return result;
    if (response.status === 202 && result?.code === 'restock_pending') return result;
    throw new TypeError('The cancellation endpoint returned an unknown or inconsistent result.');
  } catch (error) {
    if (!isApiError(error) || error.status !== 409) throw error;
    const conflict = parseResult(error.details);
    if (conflict?.code === 'idempotency_conflict' || conflict?.code === 'restock_blocked') return conflict;
    throw error;
  }
}
