import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { ProductDiscountTier } from '../types';

/** PUT /api/catalog/products/{id}/quantity-discounts. */
export function changeDiscountTiers(id: string, tiers: ProductDiscountTier[]): Promise<void> {
  return put(`${endpoints.catalogCommands}/products/${id}/quantity-discounts`, { tiers }, { auth: true });
}
