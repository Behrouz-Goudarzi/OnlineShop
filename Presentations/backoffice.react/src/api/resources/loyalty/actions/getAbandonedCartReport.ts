import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { AbandonedCartReport } from '../types';

export function getAbandonedCartReport(signal?: AbortSignal): Promise<AbandonedCartReport> {
  return get<AbandonedCartReport>(`${endpoints.abandonedCarts}/report`, { auth: true, signal });
}
