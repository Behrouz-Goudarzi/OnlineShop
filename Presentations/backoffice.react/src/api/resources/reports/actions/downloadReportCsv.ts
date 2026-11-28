import { downloadFile } from '../../../client';
import { endpoints } from '../../../config';
import type { ReportWindow } from './getDashboardReport';

/** GET /api/admin/reports/dashboard.csv — the same KPI rows as a spreadsheet-safe file. */
export function downloadDashboardCsv(query: ReportWindow = {}): Promise<Blob> {
  return downloadFile(`${endpoints.reports}/dashboard.csv`, 'text/csv', { auth: true, query: { ...query } });
}

/** GET /api/admin/reports/top-products.csv */
export function downloadTopProductsCsv(query: ReportWindow & { take?: number } = {}): Promise<Blob> {
  return downloadFile(`${endpoints.reports}/top-products.csv`, 'text/csv', { auth: true, query: { ...query } });
}
