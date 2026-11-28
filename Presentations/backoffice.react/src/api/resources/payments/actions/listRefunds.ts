import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { RefundItem } from '../types';

/**
 * GET /api/payments/refunds — newest first. Pass an order id to narrow to one order.
 * BackOffice policy; the customer never sees this list.
 */
export function listRefunds(orderId?: string, signal?: AbortSignal): Promise<RefundItem[]> {
  return get<RefundItem[]>(`${endpoints.payments}/refunds`, {
    auth: true,
    query: orderId ? { orderId } : undefined,
    signal
  });
}
