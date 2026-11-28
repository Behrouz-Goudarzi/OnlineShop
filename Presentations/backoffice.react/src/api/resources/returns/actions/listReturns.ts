import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ReturnPage } from '../types';

export interface ListReturnsQuery {
  page?: number;
  pageSize?: number;
  status?: string;
}

/** GET /api/admin/returns — the RMA queue, newest first, filtered in SQL. */
export function listReturns(query: ListReturnsQuery = {}, signal?: AbortSignal): Promise<ReturnPage> {
  return get<ReturnPage>(endpoints.returns, { auth: true, query: { ...query }, signal });
}
