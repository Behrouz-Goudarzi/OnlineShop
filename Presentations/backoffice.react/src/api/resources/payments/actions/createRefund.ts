import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { RefundItem } from '../types';

export interface CreateRefundBody {
  orderId: string;
  amount: number;
  /** Client claim only; Payments must match it to the persisted source payment currency. */
  currency: string;
  destination?: 'Wallet' | 'Gateway' | null;
  reason?: string | null;
}

/**
 * POST /api/payments/refunds — the Idempotency-Key (D-15) is generated per attempt so a double
 * click returns the first refund instead of paying the customer twice.
 */
export function createRefund(body: CreateRefundBody, idempotencyKey: string): Promise<RefundItem> {
  return post<RefundItem>(`${endpoints.payments}/refunds`, body, { auth: true, idempotencyKey });
}
