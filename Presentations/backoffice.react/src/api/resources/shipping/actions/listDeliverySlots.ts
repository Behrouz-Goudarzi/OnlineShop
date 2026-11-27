import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { DeliverySlotItem } from '../types';

/** GET /api/admin/shipping/slots — every slot, active or not. */
export function listDeliverySlots(signal?: AbortSignal): Promise<DeliverySlotItem[]> {
  return get<DeliverySlotItem[]>(`${endpoints.shipping}/slots`, { auth: true, signal });
}
