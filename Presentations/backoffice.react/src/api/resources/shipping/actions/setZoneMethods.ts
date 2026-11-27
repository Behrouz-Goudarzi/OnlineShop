import { put } from '../../../client';
import { endpoints } from '../../../config';

/** PUT /api/admin/shipping/zones/{zoneId}/methods — replaces the whole matrix row. */
export function setZoneMethods(zoneId: string, methodIds: string[]): Promise<void> {
  return put<void>(`${endpoints.shipping}/zones/${zoneId}/methods`, { methodIds }, { auth: true });
}
