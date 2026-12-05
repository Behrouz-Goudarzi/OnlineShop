import { getOnceWithStatus } from '../../../client';
import { isApiError } from '../../../errors';

export type CancellationReceiptLookupResult =
  | {
      kind: 'receipt';
      operationId: string;
      cancellationApplied: true;
      restockConfirmation: 'confirmed' | 'unconfirmed';
    }
  | { kind: 'not_found' }
  | { kind: 'needs_review'; expectedOperationId: string; receivedOperationId: string };

interface CancellationReceiptResponse {
  operationId: string;
  cancellationApplied: true;
  restockConfirmation: 'confirmed' | 'unconfirmed';
}

const uuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function isNonzeroUuid(value: unknown): value is string {
  return typeof value === 'string'
    && uuidPattern.test(value)
    && !/^0{8}-0{4}-0{4}-0{4}-0{12}$/i.test(value);
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function parseReceipt(value: unknown): CancellationReceiptResponse | undefined {
  if (!isRecord(value)
      || !isNonzeroUuid(value.operationId)
      || value.cancellationApplied !== true
      || (value.restockConfirmation !== 'confirmed' && value.restockConfirmation !== 'unconfirmed'))
    return undefined;

  return {
    operationId: value.operationId,
    cancellationApplied: true,
    restockConfirmation: value.restockConfirmation
  };
}

/** Reads the receipt for the caller's existing order and request key; it never creates or retries an intent. */
export async function getCancellationReceipt(
  orderId: string,
  requestKey: string,
  expectedOperationId?: string,
  signal?: AbortSignal
): Promise<CancellationReceiptLookupResult> {
  if (!isNonzeroUuid(orderId)) throw new TypeError('A nonzero UUID order id is required.');
  if (!isNonzeroUuid(requestKey)) throw new TypeError('A nonzero UUID request key is required.');
  if (expectedOperationId !== undefined && !isNonzeroUuid(expectedOperationId))
    throw new TypeError('The expected operation id must be a nonzero UUID.');

  let response: { status: number; data: unknown };
  try {
    response = await getOnceWithStatus<unknown>(
      `/api/v2/orders/${orderId}/cancellation-receipt`,
      { auth: true, idempotencyKey: requestKey, signal }
    );
  } catch (error) {
    if (isApiError(error) && error.status === 404) return { kind: 'not_found' };
    throw error;
  }

  if (response.status !== 200) throw new TypeError('The cancellation receipt endpoint returned an unexpected HTTP status.');

  const receipt = parseReceipt(response.data);
  if (!receipt) throw new TypeError('The cancellation receipt endpoint returned an invalid cancellation receipt.');

  if (expectedOperationId !== undefined
      && receipt.operationId.toLowerCase() !== expectedOperationId.toLowerCase())
    return { kind: 'needs_review', expectedOperationId, receivedOperationId: receipt.operationId };

  return { kind: 'receipt', ...receipt };
}
