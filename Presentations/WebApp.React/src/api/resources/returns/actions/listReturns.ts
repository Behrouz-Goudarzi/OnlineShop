import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { CustomerReturnPage } from '../types';

/** GET /api/returns — the signed-in customer's own return requests. */
export function listMyReturns(page = 1, pageSize = 10, signal?: AbortSignal): Promise<CustomerReturnPage> {
  return get<CustomerReturnPage>(endpoints.returns, { auth: true, signal, query: { page, pageSize } });
}
