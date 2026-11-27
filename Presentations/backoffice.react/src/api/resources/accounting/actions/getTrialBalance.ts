import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { TrialBalanceItem } from '../types';

/** GET /api/accounting/trial-balance — posted journal lines grouped by account. */
export function getTrialBalance(signal?: AbortSignal): Promise<TrialBalanceItem[]> {
  return get<TrialBalanceItem[]>(`${endpoints.accounting}/trial-balance`, { auth: true, signal });
}
