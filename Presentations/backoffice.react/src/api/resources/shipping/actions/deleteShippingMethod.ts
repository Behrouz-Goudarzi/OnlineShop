import { del } from '../../../client';
import { endpoints } from '../../../config';

/** DELETE /api/admin/shipping/methods/{id}. */
export function deleteShippingMethod(id: string): Promise<void> {
  return del<void>(`${endpoints.shipping}/methods/${id}`, { auth: true });
}
