import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingZone } from '../../../types';

/** GET /api/shipping/zones — active service zones. */
export function listZones(signal?: AbortSignal): Promise<ShippingZone[]> {
  return get<ShippingZone[]>(`${endpoints.shipping}/zones`, { signal });
}
