import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CancelOrderLinesResult } from '../types';

export interface CancelLineInput {
  orderLineId: string;
  quantity: number;
}

/**
 * POST /api/orders/{id}/cancel-lines — partial cancel before shipping. The goods go back into stock
 * and the response reports the money that should be refunded through the payments endpoint.
 */
export function cancelOrderLines(
  orderId: string,
  lines: CancelLineInput[],
  reason?: string | null
): Promise<CancelOrderLinesResult> {
  return post<CancelOrderLinesResult>(`${endpoints.orders}/${orderId}/cancel-lines`, {
    lines,
    reason: reason ?? null
  }, { auth: true });
}
