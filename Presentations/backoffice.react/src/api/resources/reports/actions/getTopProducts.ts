import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { TopProductRow } from '../types';
import type { ReportWindow } from './getDashboardReport';

export interface TopProductsQuery extends ReportWindow {
  take?: number;
}

/** GET /api/admin/reports/top-products — best sellers by revenue inside the window. */
export function getTopProducts(query: TopProductsQuery = {}, signal?: AbortSignal): Promise<TopProductRow[]> {
  return get<TopProductRow[]>(`${endpoints.reports}/top-products`, { auth: true, query: { ...query }, signal });
}
