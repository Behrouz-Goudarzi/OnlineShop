import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { ReturnItem } from '../types';

export type ReturnDecision = 'approve' | 'reject' | 'inspect' | 'cancel';

export interface DecideReturnBody {
  note?: string | null;
  approvedLinesAmount?: number | null;
}

/**
 * POST /api/admin/returns/{id}/{decision} — every decision goes through the return state machine,
 * so an illegal jump comes back as `return.invalid_transition` (409) instead of being persisted.
 */
export function decideReturn(id: string, decision: ReturnDecision, body: DecideReturnBody = {}): Promise<ReturnItem> {
  return post<ReturnItem>(`${endpoints.returns}/${id}/${decision}`, body, { auth: true });
}
