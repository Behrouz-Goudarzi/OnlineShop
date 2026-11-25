import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { OrderPage } from '../../../types';

/** GET /api/orders — the signed-in customer's orders, newest first. */
export function listOrders(page = 1, pageSize = 10, signal?: AbortSignal): Promise<OrderPage> {
  return get<OrderPage>(endpoints.orders, { auth: true, signal, query: { page, pageSize } });
}
