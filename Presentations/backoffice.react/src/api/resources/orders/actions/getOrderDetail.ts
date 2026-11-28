import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { OrderDetail } from '../types';

/** GET /api/orders/{id} — lines with shipped and cancelled quantities (§6). */
export function getOrderDetail(orderId: string, signal?: AbortSignal): Promise<OrderDetail> {
  return get<OrderDetail>(`${endpoints.orders}/${orderId}`, { auth: true, signal });
}
