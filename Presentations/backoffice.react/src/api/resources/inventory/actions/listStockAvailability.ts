import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { StockAvailabilityItem } from '../types';

/** GET /api/inventory/availability?productIds=a,b — on hand, reserved and available. */
export function listStockAvailability(productIds: readonly string[], signal?: AbortSignal): Promise<StockAvailabilityItem[]> {
  return get<StockAvailabilityItem[]>(`${endpoints.inventory}/availability`, {
    auth: true,
    query: { productIds: productIds.join(',') },
    signal
  });
}
