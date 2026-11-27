import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingZoneInput, ShippingZoneItem } from '../types';

/** PUT /api/admin/shipping/zones/{id}. */
export function updateShippingZone(id: string, input: ShippingZoneInput): Promise<ShippingZoneItem> {
  return put<ShippingZoneItem>(`${endpoints.shipping}/zones/${id}`, input, { auth: true });
}
