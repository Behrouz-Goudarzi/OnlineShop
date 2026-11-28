import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { SlaQueueResult } from '../types';

/** GET /api/orders/sla — orders sitting in fulfilment longer than `Orders:FulfilmentSlaHours`. */
export function listSlaQueue(signal?: AbortSignal): Promise<SlaQueueResult> {
  return get<SlaQueueResult>(`${endpoints.orders}/sla`, { auth: true, signal });
}
