import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { PurchaseReceiptItem } from '../types';

/** GET /api/inventory/purchase-receipts?status=Draft|Received|Cancelled. */
export function listPurchaseReceipts(status?: string, signal?: AbortSignal): Promise<PurchaseReceiptItem[]> {
  return get<PurchaseReceiptItem[]>(`${endpoints.inventory}/purchase-receipts`, {
    auth: true,
    query: { status },
    signal
  });
}
