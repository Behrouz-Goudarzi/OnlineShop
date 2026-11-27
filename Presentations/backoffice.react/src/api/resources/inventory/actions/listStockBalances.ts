import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { StockBalanceItem } from '../types';

/** GET /api/inventory/balances — one row per product and location. */
export function listStockBalances(signal?: AbortSignal): Promise<StockBalanceItem[]> {
  return get<StockBalanceItem[]>(`${endpoints.inventory}/balances`, { auth: true, signal });
}
