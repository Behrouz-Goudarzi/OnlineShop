import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { StockLocationItem } from '../types';

/** GET /api/inventory/locations — Warehouse policy. */
export function listStockLocations(signal?: AbortSignal): Promise<StockLocationItem[]> {
  return get<StockLocationItem[]>(`${endpoints.inventory}/locations`, { auth: true, signal });
}
