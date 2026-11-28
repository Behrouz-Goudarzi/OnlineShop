import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { TransferItem } from '../types';

/** GET /api/inventory/transfers — warehouse-to-warehouse transfers, newest first. */
export function listTransfers(status: string | undefined, signal?: AbortSignal): Promise<TransferItem[]> {
  return get<TransferItem[]>(`${endpoints.inventory}/transfers`, {
    auth: true,
    query: status ? { status } : undefined,
    signal
  });
}
