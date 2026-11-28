import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { PostingReconciliation } from '../types';

/** GET /api/accounting/postings — invoices that failed to post plus invoices with no journal entry. */
export function getPostingReconciliation(signal?: AbortSignal): Promise<PostingReconciliation> {
  return get<PostingReconciliation>(`${endpoints.accounting}/postings`, { auth: true, signal });
}
