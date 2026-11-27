import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CreateStockLocationInput } from '../types';

/** POST /api/inventory/locations — returns the new id. */
export function createStockLocation(input: CreateStockLocationInput): Promise<{ id: string }> {
  return post<{ id: string }>(`${endpoints.inventory}/locations`, input, { auth: true });
}
