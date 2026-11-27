import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { AddPurchaseReceiptLineInput } from '../types';

/** POST /api/inventory/purchase-receipts/{id}/lines — one product per receipt. */
export function addPurchaseReceiptLine(receiptId: string, input: AddPurchaseReceiptLineInput): Promise<void> {
  return post<void>(`${endpoints.inventory}/purchase-receipts/${receiptId}/lines`, input, { auth: true });
}
