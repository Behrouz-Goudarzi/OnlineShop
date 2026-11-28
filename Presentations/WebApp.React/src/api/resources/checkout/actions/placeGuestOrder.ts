import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { OrderReceipt } from '../../../types';

export interface GuestAddressRequest {
  receiverName: string;
  phone: string;
  province: string;
  city: string;
  postalCode: string;
  line1: string;
}

export interface GuestCheckoutRequest {
  address: GuestAddressRequest;
  paymentChannelId: string;
  items: { productId: string; quantity: number }[];
  shippingMethodId: string;
  shippingZoneId: string;
  deliverySlotId?: string | null;
  deliveryDate?: string | null;
  couponCode?: string | null;
}

/**
 * POST /api/checkout/guest-orders — a visitor without an account buys in one call. The server
 * applies the same address rules, stock reservation, coupon re-check and slot take as a signed-in
 * checkout, so a guest order is never a weaker order.
 */
export function placeGuestOrder(request: GuestCheckoutRequest, idempotencyKey: string): Promise<OrderReceipt> {
  return post<OrderReceipt>(`${endpoints.checkout}/guest-orders`, request, { idempotencyKey });
}
