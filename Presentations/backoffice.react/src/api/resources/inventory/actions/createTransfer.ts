import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CreateTransferInput, TransferItem } from '../types';

/** POST /api/inventory/transfers — a requested transfer; nothing leaves the source until it ships. */
export function createTransfer(input: CreateTransferInput): Promise<TransferItem> {
  return post<TransferItem>(`${endpoints.inventory}/transfers`, input, { auth: true });
}
