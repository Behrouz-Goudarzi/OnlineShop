import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingMethodItem } from '../types';

export type ToggleCommand = 'activate' | 'deactivate';

/** POST /api/admin/shipping/methods/{id}/{activate|deactivate}. */
export function changeShippingMethodStatus(id: string, command: ToggleCommand): Promise<ShippingMethodItem> {
  return post<ShippingMethodItem>(`${endpoints.shipping}/methods/${id}/${command}`, undefined, { auth: true });
}
