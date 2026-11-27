import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingMethodInput, ShippingMethodItem } from '../types';

/** POST /api/admin/shipping/methods. */
export function createShippingMethod(input: ShippingMethodInput): Promise<ShippingMethodItem> {
  return post<ShippingMethodItem>(`${endpoints.shipping}/methods`, input, { auth: true });
}
