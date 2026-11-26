import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { PaymentCallbackResult } from '../../../types';

/**
 * POST /api/payments/callback — the gateway's return trip. The signature is issued by the server
 * when the payment starts, so a hand-written URL cannot settle an order.
 */
export function confirmPayment(token: string, status: string | null, signature: string | null): Promise<PaymentCallbackResult> {
  return post<PaymentCallbackResult>(`${endpoints.payments}/callback`, { token, status, signature });
}
