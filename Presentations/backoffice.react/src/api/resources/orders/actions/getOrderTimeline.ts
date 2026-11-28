import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { OrderTimelineResult } from '../types';

/** GET /api/orders/{id}/timeline — every status change, shipment, cancellation and note. */
export function getOrderTimeline(orderId: string, signal?: AbortSignal): Promise<OrderTimelineResult> {
  return get<OrderTimelineResult>(`${endpoints.orders}/${orderId}/timeline`, { auth: true, signal });
}
