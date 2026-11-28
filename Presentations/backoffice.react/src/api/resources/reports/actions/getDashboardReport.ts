import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { DashboardReport } from '../types';

export interface ReportWindow {
  from?: string;
  to?: string;
  compare?: boolean;
}

/** GET /api/admin/reports/dashboard — KPI snapshot for a window with the previous period. */
export function getDashboardReport(query: ReportWindow = {}, signal?: AbortSignal): Promise<DashboardReport> {
  return get<DashboardReport>(`${endpoints.reports}/dashboard`, { auth: true, query: { ...query }, signal });
}
