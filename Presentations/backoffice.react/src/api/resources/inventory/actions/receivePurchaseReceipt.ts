import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/inventory/purchase-receipts/{id}/receive — posts the lines to stock. */
export function receivePurchaseReceipt(receiptId: string): Promise<void> {
  return post<void>(`${endpoints.inventory}/purchase-receipts/${receiptId}/receive`, undefined, { auth: true });
}
