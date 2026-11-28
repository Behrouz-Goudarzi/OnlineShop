import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { BackInStockRow } from '../types';

/** GET /api/inventory/back-in-stock — products with customers waiting, most waited first. */
export function listBackInStock(signal?: AbortSignal): Promise<BackInStockRow[]> {
  return get<BackInStockRow[]>(`${endpoints.inventory}/back-in-stock`, { auth: true, signal });
}
