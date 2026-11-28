import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { CouponInput } from '../types';

/**
 * PUT /api/admin/coupons/{id} — the ETag goes in `If-Match` (D-14), so a stale editor gets a 409
 * instead of silently overwriting another admin's change.
 */
export function updateCoupon(id: string, input: Omit<CouponInput, 'code'>, etag: string): Promise<{ id: string; etag: string }> {
  return put(`${endpoints.coupons}/${id}`, input, { auth: true, headers: { 'If-Match': etag } });
}
