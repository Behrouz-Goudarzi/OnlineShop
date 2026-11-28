import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CheckoutOrderRequest, OrderReceipt } from '../../../types';

/**
 * POST /api/checkout/orders — one page, one call. The handler behind it is the ordinary create-order
 * command, so idempotency, the stock reservation, the coupon re-check, the cash-on-delivery rules and
 * the delivery-slot take all run exactly once.
 */
export function placeCheckoutOrder(request: CheckoutOrderRequest, idempotencyKey: string): Promise<OrderReceipt> {
  return post<OrderReceipt>(`${endpoints.checkout}/orders`, request, { auth: true, idempotencyKey });
}
