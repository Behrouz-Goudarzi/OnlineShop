import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingMethodInput, ShippingMethodItem } from '../types';

/** PUT /api/admin/shipping/methods/{id}. */
export function updateShippingMethod(id: string, input: ShippingMethodInput): Promise<ShippingMethodItem> {
  return put<ShippingMethodItem>(`${endpoints.shipping}/methods/${id}`, input, { auth: true });
}
