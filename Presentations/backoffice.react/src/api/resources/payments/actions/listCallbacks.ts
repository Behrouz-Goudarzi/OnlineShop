import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { GatewayCallbackItem } from '../types';

/**
 * GET /api/payments/callbacks — the raw callback audit trail. Support uses it when a customer
 * says they paid but the order is still pending.
 */
export function listCallbacks(orderId?: string, signal?: AbortSignal): Promise<GatewayCallbackItem[]> {
  return get<GatewayCallbackItem[]>(`${endpoints.payments}/callbacks`, {
    auth: true,
    query: orderId ? { orderId } : undefined,
    signal
  });
}
