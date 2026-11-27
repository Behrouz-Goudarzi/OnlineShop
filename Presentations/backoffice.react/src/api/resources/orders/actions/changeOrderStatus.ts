import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { ChangeOrderStatusResult } from '../types';

/** PUT /api/orders/{id}/status — the domain allows only specific transitions. */
export function changeOrderStatus(orderId: string, status: string): Promise<ChangeOrderStatusResult> {
  return put<ChangeOrderStatusResult>(`${endpoints.orders}/${orderId}/status`, { status }, { auth: true });
}
