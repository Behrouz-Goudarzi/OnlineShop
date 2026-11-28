import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { OutboxItem } from '../types';

/** GET /api/inventory/outbox — pending or failed inventory notifications. */
export function listOutbox(status: 'pending' | 'failed' | 'processed', signal?: AbortSignal): Promise<OutboxItem[]> {
  return get<OutboxItem[]>(`${endpoints.inventory}/outbox`, { auth: true, query: { status }, signal });
}
