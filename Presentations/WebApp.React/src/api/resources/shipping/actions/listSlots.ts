import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingSlot } from '../../../types';

/** GET /api/shipping/slots — delivery windows valid for the zone and method. */
export function listSlots(zoneId?: string, methodId?: string, signal?: AbortSignal): Promise<ShippingSlot[]> {
  return get<ShippingSlot[]>(`${endpoints.shipping}/slots`, { signal, query: { zoneId, methodId } });
}
