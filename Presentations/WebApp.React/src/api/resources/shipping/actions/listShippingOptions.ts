import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ShippingOptionsSnapshot } from '../../../types';

/**
 * GET /api/shipping/options — the zone that serves a city, the methods it allows and the delivery
 * slots with free places. Public, so a guest sees the same delivery promise before signing in.
 */
export function listShippingOptions(
  city: string,
  subtotal: number,
  signal?: AbortSignal
): Promise<ShippingOptionsSnapshot> {
  return get<ShippingOptionsSnapshot>(`${endpoints.shipping}/options`, { query: { city, subtotal }, signal });
}
