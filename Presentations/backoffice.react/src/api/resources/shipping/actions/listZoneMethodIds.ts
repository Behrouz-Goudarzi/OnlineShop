import { get } from '../../../client';
import { endpoints } from '../../../config';

/** GET /api/admin/shipping/zones/{zoneId}/methods — ids only, including inactive methods. */
export function listZoneMethodIds(zoneId: string, signal?: AbortSignal): Promise<string[]> {
  return get<string[]>(`${endpoints.shipping}/zones/${zoneId}/methods`, { auth: true, signal });
}
