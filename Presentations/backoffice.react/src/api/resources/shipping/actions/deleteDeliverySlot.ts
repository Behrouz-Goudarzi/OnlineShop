import { del } from '../../../client';
import { endpoints } from '../../../config';

/** DELETE /api/admin/shipping/slots/{id}. */
export function deleteDeliverySlot(id: string): Promise<void> {
  return del<void>(`${endpoints.shipping}/slots/${id}`, { auth: true });
}
