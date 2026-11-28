import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/admin/coupons/{id}/status — Active, Disabled or Archived. */
export function changeCouponStatus(id: string, status: 'Active' | 'Disabled' | 'Archived'): Promise<{ id: string; status: string }> {
  return post(`${endpoints.coupons}/${id}/status`, { status }, { auth: true });
}
