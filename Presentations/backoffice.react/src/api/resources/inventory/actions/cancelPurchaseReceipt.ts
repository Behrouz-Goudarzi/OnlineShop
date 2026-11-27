import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/inventory/purchase-receipts/{id}/cancel — only a draft can be cancelled. */
export function cancelPurchaseReceipt(receiptId: string): Promise<void> {
  return post<void>(`${endpoints.inventory}/purchase-receipts/${receiptId}/cancel`, undefined, { auth: true });
}
