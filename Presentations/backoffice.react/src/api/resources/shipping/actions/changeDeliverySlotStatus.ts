import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { DeliverySlotItem } from '../types';
import type { ToggleCommand } from './changeShippingMethodStatus';

/** POST /api/admin/shipping/slots/{id}/{activate|deactivate}. */
export function changeDeliverySlotStatus(id: string, command: ToggleCommand): Promise<DeliverySlotItem> {
  return post<DeliverySlotItem>(`${endpoints.shipping}/slots/${id}/${command}`, undefined, { auth: true });
}
