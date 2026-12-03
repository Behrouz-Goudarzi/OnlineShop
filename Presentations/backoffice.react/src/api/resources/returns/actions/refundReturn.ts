import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { ReturnItem } from '../types';

/**
 * POST /api/admin/returns/{id}/refund — finalizes Returns from persisted matching Payments evidence.
 * This endpoint never starts a financial operation.
 */
export function refundReturn(id: string, idempotencyKey: string, note?: string | null): Promise<ReturnItem> {
  return post<ReturnItem>(`${endpoints.returns}/${id}/refund`, { note: note ?? null }, {
    auth: true,
    idempotencyKey
  });
}
