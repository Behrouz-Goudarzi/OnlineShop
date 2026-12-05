import { ApiError } from '../../errors';

export interface StoredPaymentIntent {
  key: string;
  paymentId?: string;
  definitiveFailure?: boolean;
}

function storageKey(orderId: string, channelId: string): string {
  return `payment-intent:${orderId}:${channelId}`;
}

function readIntent(orderId: string, channelId: string): StoredPaymentIntent | null {
  const raw = window.sessionStorage.getItem(storageKey(orderId, channelId));
  if (!raw) return null;
  const parsed = JSON.parse(raw) as StoredPaymentIntent;
  if (!parsed || typeof parsed.key !== 'string' || !parsed.key) throw new Error('Invalid stored payment intent.');
  return parsed;
}

function writeIntent(orderId: string, channelId: string, intent: StoredPaymentIntent): void {
  window.sessionStorage.setItem(storageKey(orderId, channelId), JSON.stringify(intent));
  const saved = readIntent(orderId, channelId);
  if (saved?.key !== intent.key) throw new Error('Could not persist the payment intent.');
}

function createKey(): string {
  if (globalThis.crypto?.randomUUID) return globalThis.crypto.randomUUID();
  if (!globalThis.crypto?.getRandomValues) throw new Error('This browser cannot create a secure payment request key.');
  const bytes = globalThis.crypto.getRandomValues(new Uint8Array(16));
  bytes[6] = (bytes[6]! & 0x0f) | 0x40;
  bytes[8] = (bytes[8]! & 0x3f) | 0x80;
  const hex = Array.from(bytes, (value) => value.toString(16).padStart(2, '0'));
  return `${hex.slice(0, 4).join('')}-${hex.slice(4, 6).join('')}-${hex.slice(6, 8).join('')}-${hex.slice(8, 10).join('')}-${hex.slice(10).join('')}`;
}

export function preparePaymentIntent(orderId: string, channelId: string): StoredPaymentIntent {
  const current = readIntent(orderId, channelId);
  if (current && !current.definitiveFailure) return current;

  const next = { key: createKey() };
  writeIntent(orderId, channelId, next);
  return next;
}

export function recordStartedPayment(orderId: string, channelId: string, key: string, paymentId: string): void {
  try {
    const current = readIntent(orderId, channelId);
    if (current?.key === key) writeIntent(orderId, channelId, { key, paymentId });
  } catch {
    // The key was persisted before the request; a post-response storage failure must not block redirecting.
  }
}

export function clearCompletedPaymentIntent(paymentId: string): void {
  try {
    const matchingKeys: string[] = [];
    for (let index = 0; index < window.sessionStorage.length; index += 1) {
      const key = window.sessionStorage.key(index);
      if (!key?.startsWith('payment-intent:')) continue;
      const raw = window.sessionStorage.getItem(key);
      if (!raw) continue;
      const intent = JSON.parse(raw) as StoredPaymentIntent;
      if (intent.paymentId === paymentId) matchingKeys.push(key);
    }
    matchingKeys.forEach((key) => window.sessionStorage.removeItem(key));
  } catch {
    // Payment completion must remain visible even when browser storage was cleared or blocked.
  }
}

export function recordDefinitivePaymentFailure(orderId: string, channelId: string, key: string, failure: unknown): void {
  if (!(failure instanceof ApiError) || typeof failure.details !== 'object' || failure.details === null) return;
  const code = (failure.details as Record<string, unknown>).code;
  if (failure.status < 400 || failure.status >= 500
    || code === 'payment.start_under_review') return;
  try {
    const current = readIntent(orderId, channelId);
    if (current?.key !== key) return;
    if (failure.status === 409) {
      window.sessionStorage.removeItem(storageKey(orderId, channelId));
      return;
    }
    writeIntent(orderId, channelId, { ...current, definitiveFailure: true });
  } catch {
    // Preserve the original request failure; the next attempt still fails closed if storage is unavailable.
  }
}
