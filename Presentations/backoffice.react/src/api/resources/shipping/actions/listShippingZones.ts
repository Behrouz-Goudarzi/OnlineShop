import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingZoneItem } from '../types';

/** GET /api/admin/shipping/zones — includes inactive zones. */
export function listShippingZones(signal?: AbortSignal): Promise<ShippingZoneItem[]> {
  return get<ShippingZoneItem[]>(`${endpoints.shipping}/zones`, { auth: true, signal });
}
