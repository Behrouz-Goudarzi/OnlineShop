import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingMethodItem } from '../types';

/** GET /api/admin/shipping/methods — includes inactive methods for the editor. */
export function listShippingMethods(signal?: AbortSignal): Promise<ShippingMethodItem[]> {
  return get<ShippingMethodItem[]>(`${endpoints.shipping}/methods`, { auth: true, signal });
}
