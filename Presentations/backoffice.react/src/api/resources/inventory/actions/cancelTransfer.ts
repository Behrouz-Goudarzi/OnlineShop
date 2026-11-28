import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { TransferItem } from '../types';

/** POST /api/inventory/transfers/{id}/cancel — returns whatever has not arrived to the source. */
export function cancelTransfer(id: string): Promise<TransferItem> {
  return post<TransferItem>(`${endpoints.inventory}/transfers/${id}/cancel`, undefined, { auth: true });
}
