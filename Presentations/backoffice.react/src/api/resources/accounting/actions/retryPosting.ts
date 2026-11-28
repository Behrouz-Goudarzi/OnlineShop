import { post } from '../../../client';
import { endpoints } from '../../../config';

export interface RetryPostingResult {
  resolved: boolean;
  alreadyResolved: boolean;
}

/** POST /api/accounting/postings/{id}/retry — idempotent per invoice. */
export function retryPosting(failureId: string): Promise<RetryPostingResult> {
  return post<RetryPostingResult>(`${endpoints.accounting}/postings/${failureId}/retry`, {}, { auth: true });
}
