import { del } from '../../../client';
import { endpoints } from '../../../config';

/** DELETE /api/admin/shipping/zones/{id}. */
export function deleteShippingZone(id: string): Promise<void> {
  return del<void>(`${endpoints.shipping}/zones/${id}`, { auth: true });
}
