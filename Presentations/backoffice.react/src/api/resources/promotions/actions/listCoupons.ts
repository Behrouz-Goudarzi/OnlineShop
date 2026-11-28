import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { CouponPage } from '../types';

export interface ListCouponsQuery {
  page?: number;
  pageSize?: number;
  search?: string;
  status?: string;
}

/** GET /api/admin/coupons — paged, Admin only. */
export function listCoupons(query: ListCouponsQuery = {}, signal?: AbortSignal): Promise<CouponPage> {
  return get<CouponPage>(endpoints.coupons, { auth: true, query: { ...query }, signal });
}
