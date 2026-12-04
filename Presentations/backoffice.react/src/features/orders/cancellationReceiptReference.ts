import type { CancellationReceiptLookupResult } from '../../api/resources/orders/actions/getCancellationReceipt';

export interface CancellationReceiptReference {
  readonly version: 1;
  readonly apiBaseUrl: string;
  readonly operatorId: string;
  readonly orderId: string;
  readonly idempotencyKey: string;
  readonly expectedOperationId?: string;
}

export interface CancellationReceiptReferenceInput {
  readonly apiBaseUrl: string;
  readonly operatorId: string;
  readonly orderId: string;
  readonly idempotencyKey: string;
  readonly expectedOperationId?: string;
}

export interface CancellationReceiptReferenceContext {
  readonly apiBaseUrl: string;
  readonly orderId: string | null;
  readonly session: {
    readonly status: 'loading' | 'anonymous' | 'authenticated';
    /** A non-secret identifier for this in-memory login session; never an access token. */
    readonly sessionIdentity: string | null;
    readonly operatorId: string | null;
    readonly impersonating: boolean;
  };
}

export type CancellationReceiptReferenceInspection =
  | {
      readonly kind: 'manual_review_required';
      readonly reason: 'invalid_reference' | 'context_unavailable' | 'context_mismatch' | 'context_changed';
    }
  | { readonly kind: 'observed'; readonly observation: CancellationReceiptLookupResult };

export type LookupCancellationReceipt = (
  orderId: string,
  idempotencyKey: string,
  expectedOperationId?: string
) => Promise<CancellationReceiptLookupResult>;

interface ContextSnapshot {
  apiBaseUrl: string;
  orderIdentity: string;
  sessionIdentity: string;
  operatorId: string;
}

const uuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const zeroUuidPattern = /^0{8}-0{4}-0{4}-0{4}-0{12}$/i;
const referenceKeys = new Set([
  'version', 'apiBaseUrl', 'operatorId', 'orderId', 'idempotencyKey', 'expectedOperationId'
]);

function normalizedUuid(value: unknown): string | null {
  return typeof value === 'string' && uuidPattern.test(value) && !zeroUuidPattern.test(value)
    ? value.toLowerCase()
    : null;
}

function normalizedApiBaseUrl(value: unknown): string | null {
  if (typeof value !== 'string' || value.length === 0 || value.trim() !== value) return null;

  try {
    const url = new URL(value);
    if ((url.protocol !== 'http:' && url.protocol !== 'https:')
        || url.username || url.password || url.search || url.hash)
      return null;

    const path = url.pathname.replace(/\/+$/, '');
    return `${url.origin}${path}`;
  } catch {
    return null;
  }
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function parseReference(value: unknown): CancellationReceiptReference | null {
  if (!isRecord(value)
      || Object.keys(value).some(key => !referenceKeys.has(key))
      || value.version !== 1
      || normalizedApiBaseUrl(value.apiBaseUrl) === null
      || typeof value.operatorId !== 'string'
      || value.operatorId.length === 0
      || value.operatorId.trim() !== value.operatorId
      || normalizedUuid(value.orderId) === null
      || normalizedUuid(value.idempotencyKey) === null
      || (value.expectedOperationId !== undefined && normalizedUuid(value.expectedOperationId) === null))
    return null;

  return Object.freeze({
    version: 1,
    apiBaseUrl: value.apiBaseUrl as string,
    operatorId: value.operatorId,
    orderId: value.orderId as string,
    idempotencyKey: value.idempotencyKey as string,
    ...(value.expectedOperationId !== undefined
      ? { expectedOperationId: value.expectedOperationId as string }
      : {})
  });
}

/** Creates a versioned, read-only receipt reference without copying request or authentication data. */
export function createCancellationReceiptReference(
  input: CancellationReceiptReferenceInput
): CancellationReceiptReference | undefined {
  return parseReference({
    version: 1,
    apiBaseUrl: input.apiBaseUrl,
    operatorId: input.operatorId,
    orderId: input.orderId,
    idempotencyKey: input.idempotencyKey,
    ...(input.expectedOperationId !== undefined
      ? { expectedOperationId: input.expectedOperationId }
      : {})
  }) ?? undefined;
}

function readContext(getCurrentContext: () => unknown): ContextSnapshot | null {
  let value: unknown;
  try {
    value = getCurrentContext();
  } catch {
    return null;
  }

  if (!isRecord(value) || !isRecord(value.session)) return null;
  const session = value.session;
  if (session.status !== 'authenticated'
      || session.impersonating !== false
      || typeof session.sessionIdentity !== 'string'
      || session.sessionIdentity.length === 0
      || session.sessionIdentity.trim() !== session.sessionIdentity
      || typeof session.operatorId !== 'string'
      || session.operatorId.length === 0
      || session.operatorId.trim() !== session.operatorId)
    return null;

  const apiBaseUrl = normalizedApiBaseUrl(value.apiBaseUrl);
  const orderIdentity = normalizedUuid(value.orderId);
  if (!apiBaseUrl || !orderIdentity) return null;

  return {
    apiBaseUrl,
    orderIdentity,
    sessionIdentity: session.sessionIdentity,
    operatorId: session.operatorId
  };
}

function matchesReference(
  context: ContextSnapshot,
  reference: CancellationReceiptReference
): boolean {
  return context.apiBaseUrl === normalizedApiBaseUrl(reference.apiBaseUrl)
    && context.orderIdentity === normalizedUuid(reference.orderId)
    && context.operatorId === reference.operatorId;
}

function sameContext(left: ContextSnapshot, right: ContextSnapshot): boolean {
  return left.apiBaseUrl === right.apiBaseUrl
    && left.orderIdentity === right.orderIdentity
    && left.sessionIdentity === right.sessionIdentity
    && left.operatorId === right.operatorId;
}

function snapshotObservation(
  observation: CancellationReceiptLookupResult
): CancellationReceiptLookupResult {
  if (observation.kind === 'receipt')
    return Object.freeze({
      kind: 'receipt',
      operationId: observation.operationId,
      cancellationApplied: true,
      restockConfirmation: observation.restockConfirmation
    });

  if (observation.kind === 'needs_review')
    return Object.freeze({
      kind: 'needs_review',
      expectedOperationId: observation.expectedOperationId,
      receivedOperationId: observation.receivedOperationId
    });

  return Object.freeze({ kind: 'not_found' });
}

/** Performs one receipt GET only while the independently supplied order, API destination, and session still match. */
export async function inspectCancellationReceiptReference(
  referenceValue: unknown,
  getCurrentContext: () => unknown,
  lookup: LookupCancellationReceipt
): Promise<CancellationReceiptReferenceInspection> {
  const reference = parseReference(referenceValue);
  if (!reference) return Object.freeze({ kind: 'manual_review_required', reason: 'invalid_reference' });

  const initialContext = readContext(getCurrentContext);
  if (!initialContext)
    return Object.freeze({ kind: 'manual_review_required', reason: 'context_unavailable' });
  if (!matchesReference(initialContext, reference))
    return Object.freeze({ kind: 'manual_review_required', reason: 'context_mismatch' });

  const observation = await lookup(
    reference.orderId,
    reference.idempotencyKey,
    reference.expectedOperationId
  );

  const currentContext = readContext(getCurrentContext);
  if (!currentContext || !sameContext(initialContext, currentContext)
      || !matchesReference(currentContext, reference))
    return Object.freeze({ kind: 'manual_review_required', reason: 'context_changed' });

  return Object.freeze({ kind: 'observed', observation: snapshotObservation(observation) });
}
