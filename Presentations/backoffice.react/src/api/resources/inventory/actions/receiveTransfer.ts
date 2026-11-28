import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { TransferItem } from '../types';

/** POST /api/inventory/transfers/{id}/receive — books what actually arrived at the destination. */
export function receiveTransfer(id: string, lines: Array<{ productId: string; quantity: number }>): Promise<TransferItem> {
  return post<TransferItem>(`${endpoints.inventory}/transfers/${id}/receive`, { lines }, { auth: true });
}
