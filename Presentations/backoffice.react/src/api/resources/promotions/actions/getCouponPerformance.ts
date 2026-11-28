import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { CouponPerformance } from '../types';

/** GET /api/admin/coupons/{id}/performance — reserved, consumed, released and discount given. */
export function getCouponPerformance(id: string, signal?: AbortSignal): Promise<CouponPerformance> {
  return get<CouponPerformance>(`${endpoints.coupons}/${id}/performance`, { auth: true, signal });
}
