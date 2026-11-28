import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { FiscalPeriodRow } from '../types';

/** GET /api/accounting/periods */
export function listFiscalPeriods(signal?: AbortSignal): Promise<FiscalPeriodRow[]> {
  return get<FiscalPeriodRow[]>(`${endpoints.accounting}/periods`, { auth: true, signal });
}
