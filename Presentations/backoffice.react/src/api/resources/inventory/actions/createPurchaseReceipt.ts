import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CreatePurchaseReceiptInput } from '../types';

/** POST /api/inventory/purchase-receipts — creates a draft supplier invoice. */
export function createPurchaseReceipt(input: CreatePurchaseReceiptInput): Promise<{ id: string }> {
  return post<{ id: string }>(`${endpoints.inventory}/purchase-receipts`, input, { auth: true });
}
