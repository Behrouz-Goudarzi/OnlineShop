import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { DeliverySlotInput, DeliverySlotItem } from '../types';

/** POST /api/admin/shipping/slots. */
export function createDeliverySlot(input: DeliverySlotInput): Promise<DeliverySlotItem> {
  return post<DeliverySlotItem>(`${endpoints.shipping}/slots`, input, { auth: true });
}
