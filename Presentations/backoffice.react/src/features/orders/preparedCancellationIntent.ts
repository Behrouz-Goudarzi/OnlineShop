import {
  cancelOrderLinesV2,
  type CancelOrderLineV2Input,
  type CancelOrderLinesV2Result
} from '../../api/resources/orders/actions/cancelOrderLinesV2';
import { API_BASE_URL } from '../../api/config';
import {
  createCancellationReceiptReference,
  type CancellationReceiptReference
} from './cancellationReceiptReference';

export interface PreparedCancellationContext {
  readonly apiBaseUrl: string;
  readonly orderId: string;
  readonly session: {
    readonly status: 'loading' | 'anonymous' | 'authenticated';
    readonly sessionIdentity: string | null;
    readonly operatorId: string | null;
    readonly impersonating: boolean;
  };
}

export type PreparedCancellationPhase =
  | 'prepared'
  | 'invalidated'
  | 'sending'
  | 'confirmed'
  | 'restock_pending'
  | 'restock_blocked'
  | 'idempotency_conflict'
  | 'outcome_unknown';

export interface PreparedCancellationRequest {
  readonly orderId: string;
  readonly lines: readonly Readonly<CancelOrderLineV2Input>[];
  readonly reason: string | null;
  readonly idempotencyKey: string;
}

export interface PreparedCancellationState {
  readonly phase: PreparedCancellationPhase;
  readonly reference: CancellationReceiptReference;
  readonly result?: CancelOrderLinesV2Result;
  readonly error?: unknown;
}

interface PrepareCancellationInput {
  readonly getCurrentContext: () => PreparedCancellationContext;
  readonly lines: readonly CancelOrderLineV2Input[];
  readonly reason?: string | null;
}

interface ContextSnapshot {
  readonly apiBaseUrl: string;
  readonly orderId: string;
  readonly sessionIdentity: string;
  readonly operatorId: string;
}

function snapshotContext(context: PreparedCancellationContext): ContextSnapshot | null {
  if (context.session.status !== 'authenticated'
      || context.session.impersonating
      || typeof context.session.sessionIdentity !== 'string'
      || context.session.sessionIdentity.length === 0
      || typeof context.session.operatorId !== 'string')
    return null;

  return Object.freeze({
    apiBaseUrl: context.apiBaseUrl,
    orderId: context.orderId,
    sessionIdentity: context.session.sessionIdentity,
    operatorId: context.session.operatorId
  });
}

function sameContext(left: ContextSnapshot, right: ContextSnapshot | null): boolean {
  return right !== null
    && left.apiBaseUrl === right.apiBaseUrl
    && left.orderId === right.orderId
    && left.sessionIdentity === right.sessionIdentity
    && left.operatorId === right.operatorId;
}

function createIntentKey(): string {
  const key = globalThis.crypto?.randomUUID?.();
  if (typeof key !== 'string'
      || !/^(?!0{8}-0{4}-0{4}-0{4}-0{12}$)[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(key))
    throw new Error('crypto.randomUUID is required before preparing a cancellation request.');
  return key;
}

function matchesReference(value: unknown, reference: CancellationReceiptReference): boolean {
  if (typeof value !== 'object' || value === null || Array.isArray(value)) return false;
  const candidate = value as Record<string, unknown>;
  const expected = reference as unknown as Record<string, unknown>;
  const candidateKeys = Object.keys(candidate).sort();
  const expectedKeys = Object.keys(expected).sort();
  return candidateKeys.length === expectedKeys.length
    && candidateKeys.every((key, index) => key === expectedKeys[index] && candidate[key] === expected[key]);
}

/**
 * Prepares one immutable v2 request and its reference. Call observeContext for every observed
 * order, API destination, session, or operator transition so a change remains invalidating even
 * if the original values later return. Nothing is sent until the reference has been approved and
 * manually recorded, followed by an explicit send call.
 */
export function prepareCancellationIntent({ getCurrentContext, lines, reason }: PrepareCancellationInput) {
  const initialContext = snapshotContext(getCurrentContext());
  if (!initialContext) throw new Error('A non-impersonated authenticated operator is required.');
  if (initialContext.apiBaseUrl !== API_BASE_URL)
    throw new Error('The prepared cancellation destination does not match the configured API.');

  const idempotencyKey = createIntentKey();
  const reference = createCancellationReceiptReference({
    apiBaseUrl: initialContext.apiBaseUrl,
    operatorId: initialContext.operatorId,
    orderId: initialContext.orderId,
    idempotencyKey
  });
  if (!reference) throw new Error('The prepared cancellation context is invalid.');

  const immutableLines = Object.freeze(lines.map(line => Object.freeze({
    orderLineId: line.orderLineId,
    quantity: line.quantity
  })));
  const request: PreparedCancellationRequest = Object.freeze({
    orderId: initialContext.orderId,
    lines: immutableLines,
    reason: reason ?? null,
    idempotencyKey
  });

  let phase: PreparedCancellationPhase = 'prepared';
  let retentionLocationApproved = false;
  let referenceManuallyRecorded = false;
  let result: CancelOrderLinesV2Result | undefined;
  let error: unknown;
  let inFlight: Promise<PreparedCancellationState> | undefined;

  const snapshotState = (): PreparedCancellationState => Object.freeze({
    phase,
    reference,
    ...(result ? { result } : {}),
    ...(error !== undefined ? { error } : {})
  });

  const invalidateIfContextChanged = (): boolean => {
    if (phase === 'invalidated') return true;
    if (!sameContext(initialContext, snapshotContext(getCurrentContext()))) {
      phase = 'invalidated';
      return true;
    }
    return false;
  };

  return Object.freeze({
    reference,
    request,
    getState: snapshotState,
    observeContext(nextContext: PreparedCancellationContext): void {
      if (phase === 'prepared' && !sameContext(initialContext, snapshotContext(nextContext)))
        phase = 'invalidated';
    },
    confirmApprovedRetentionLocation(candidate: unknown): boolean {
      if (phase !== 'prepared') return false;
      if (invalidateIfContextChanged() || !matchesReference(candidate, reference)) return false;
      retentionLocationApproved = true;
      return true;
    },
    confirmManualRecording(candidate: unknown): boolean {
      if (phase !== 'prepared') return false;
      if (invalidateIfContextChanged() || !matchesReference(candidate, reference)) return false;
      referenceManuallyRecorded = true;
      return true;
    },
    send(): Promise<PreparedCancellationState> {
      if (phase === 'sending' && inFlight) return inFlight;
      if (phase !== 'prepared') return Promise.resolve(snapshotState());
      if (invalidateIfContextChanged()) return Promise.resolve(snapshotState());
      if (!retentionLocationApproved || !referenceManuallyRecorded)
        return Promise.resolve(snapshotState());

      phase = 'sending';
      inFlight = cancelOrderLinesV2(
        request.orderId,
        request.lines,
        request.reason,
        reference.idempotencyKey,
        'prepared'
      )
        .then(sentResult => {
          result = sentResult;
          phase = sentResult.code;
          return snapshotState();
        })
        .catch(sendError => {
          error = sendError;
          phase = 'outcome_unknown';
          return snapshotState();
        })
        .finally(() => { inFlight = undefined; });
      return inFlight;
    }
  });
}
