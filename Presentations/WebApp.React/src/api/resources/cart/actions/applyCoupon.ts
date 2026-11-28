import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { ApplyCouponResponse, CartQuoteItemRequest } from '../../../types';

export interface ApplyCouponRequest {
  code: string;
  items: CartQuoteItemRequest[];
  shippingZoneId?: string | null;
  shippingMethodId?: string | null;
  deliverySlotId?: string | null;
}

/**
 * POST /api/cart/coupon — the server validates the code against the discounted subtotal (D-03,
 * D-10) and returns the whole re-priced cart. A rejected code comes back as 422 with a stable
 * error code and a Persian reason, so the field can explain exactly why it failed.
 */
export function applyCoupon(request: ApplyCouponRequest, signal?: AbortSignal): Promise<ApplyCouponResponse> {
  return post<ApplyCouponResponse>(`${endpoints.cart}/coupon`, request, { signal });
}
