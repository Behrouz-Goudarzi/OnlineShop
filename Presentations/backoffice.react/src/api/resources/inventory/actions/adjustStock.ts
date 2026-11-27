import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { AdjustStockInput } from '../types';

/** POST /api/inventory/adjustments — positive adds stock, negative removes it. */
export function adjustStock(input: AdjustStockInput): Promise<void> {
  return post<void>(`${endpoints.inventory}/adjustments`, input, { auth: true });
}
