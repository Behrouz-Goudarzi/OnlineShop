import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { ShipOrderResult } from '../types';

export interface ShipLineInput {
  orderLineId: string;
  quantity: number;
}

/**
 * POST /api/orders/{id}/ship — partial shipment. The order becomes `PartiallyShipped` until every
 * line is on its way, so the rest stays in the fulfilment queue.
 */
export function shipOrder(
  orderId: string,
  lines: ShipLineInput[],
  carrier?: string | null,
  trackingNumber?: string | null
): Promise<ShipOrderResult> {
  return post<ShipOrderResult>(`${endpoints.orders}/${orderId}/ship`, {
    lines,
    carrier: carrier ?? null,
    trackingNumber: trackingNumber ?? null
  }, { auth: true });
}
