import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { StockLedgerItem } from '../types';

/** GET /api/inventory/ledger — the API returns the latest 200 movements. */
export function listStockLedger(signal?: AbortSignal): Promise<StockLedgerItem[]> {
  return get<StockLedgerItem[]>(`${endpoints.inventory}/ledger`, { auth: true, signal });
}
