import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { OrderPage } from '../types';

export interface ListOrdersQuery {
  page?: number;
  pageSize?: number;
  q?: string;
}

/** GET /api/orders — the API pages server-side and exposes no status or text filter. */
export function listOrders(query: ListOrdersQuery = {}, signal?: AbortSignal): Promise<OrderPage> {
  return get<OrderPage>(endpoints.orders, { auth: true, query: { ...query }, signal });
}
