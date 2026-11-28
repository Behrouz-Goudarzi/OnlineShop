import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { FiscalPeriodRow } from '../types';

/** POST /api/accounting/periods/{id}/reopen */
export function reopenFiscalPeriod(periodId: string): Promise<FiscalPeriodRow> {
  return post<FiscalPeriodRow>(`${endpoints.accounting}/periods/${periodId}/reopen`, {}, { auth: true });
}
