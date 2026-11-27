import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { AccountItem } from '../types';

/** GET /api/accounting/accounts — active accounts ordered by code. */
export function listAccounts(signal?: AbortSignal): Promise<AccountItem[]> {
  return get<AccountItem[]>(`${endpoints.accounting}/accounts`, { auth: true, signal });
}
