import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CouponInput } from '../types';

/** POST /api/admin/coupons — creates a code in the Draft state. */
export function createCoupon(input: CouponInput): Promise<{ id: string; code: string; status: string }> {
  return post(`${endpoints.coupons}`, input, { auth: true });
}
