import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { TransferItem } from '../types';

/** POST /api/inventory/transfers/{id}/ship — books the goods out of the source location. */
export function shipTransfer(id: string): Promise<TransferItem> {
  return post<TransferItem>(`${endpoints.inventory}/transfers/${id}/ship`, undefined, { auth: true });
}
