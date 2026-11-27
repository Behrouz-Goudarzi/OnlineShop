import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { DeliverySlotInput, DeliverySlotItem } from '../types';

/** PUT /api/admin/shipping/slots/{id}. */
export function updateDeliverySlot(id: string, input: DeliverySlotInput): Promise<DeliverySlotItem> {
  return put<DeliverySlotItem>(`${endpoints.shipping}/slots/${id}`, input, { auth: true });
}
