import { post } from '../../../client';
import { endpoints } from '../../../config';

/**
 * POST /api/payments/verify-pending — asks the provider about every payment whose callback never
 * arrived. Returns how many were settled by the sweep.
 */
export function verifyPendingPayments(): Promise<{ settled: number }> {
  return post<{ settled: number }>(`${endpoints.payments}/verify-pending`, {}, { auth: true });
}
