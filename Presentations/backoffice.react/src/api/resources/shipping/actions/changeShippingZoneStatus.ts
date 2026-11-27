import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingZoneItem } from '../types';
import type { ToggleCommand } from './changeShippingMethodStatus';

/** POST /api/admin/shipping/zones/{id}/{activate|deactivate}. */
export function changeShippingZoneStatus(id: string, command: ToggleCommand): Promise<ShippingZoneItem> {
  return post<ShippingZoneItem>(`${endpoints.shipping}/zones/${id}/${command}`, undefined, { auth: true });
}
