import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingMethod } from '../../../types';

/** GET /api/shipping/methods — every active shipping method, public. */
export function listMethods(signal?: AbortSignal): Promise<ShippingMethod[]> {
  return get<ShippingMethod[]>(`${endpoints.shipping}/methods`, { signal });
}
