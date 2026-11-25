import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingMethod } from '../../../types';

/** GET /api/shipping/zones/{zoneId}/methods — methods the zone actually serves. */
export function listZoneMethods(zoneId: string, signal?: AbortSignal): Promise<ShippingMethod[]> {
  return get<ShippingMethod[]>(`${endpoints.shipping}/zones/${encodeURIComponent(zoneId)}/methods`, { signal });
}
