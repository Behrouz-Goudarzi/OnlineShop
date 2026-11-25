import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { OrderReceipt, OrderRequest } from '../../../types';

/** POST /api/orders — submits a confirmed order; the key makes a retry safe. */
export function placeOrder(request: OrderRequest, idempotencyKey: string): Promise<OrderReceipt> {
  return post<OrderReceipt>(endpoints.orders, request, { auth: true, idempotencyKey });
}
