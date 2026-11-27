import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingZoneInput, ShippingZoneItem } from '../types';

/** POST /api/admin/shipping/zones. */
export function createShippingZone(input: ShippingZoneInput): Promise<ShippingZoneItem> {
  return post<ShippingZoneItem>(`${endpoints.shipping}/zones`, input, { auth: true });
}
