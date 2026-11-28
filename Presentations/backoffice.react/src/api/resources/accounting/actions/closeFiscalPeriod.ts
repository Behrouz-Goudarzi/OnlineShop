import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { FiscalPeriodRow } from '../types';

/** POST /api/accounting/periods/{id}/close — refused with 409 while a payment is still pending. */
export function closeFiscalPeriod(periodId: string): Promise<FiscalPeriodRow> {
  return post<FiscalPeriodRow>(`${endpoints.accounting}/periods/${periodId}/close`, {}, { auth: true });
}
