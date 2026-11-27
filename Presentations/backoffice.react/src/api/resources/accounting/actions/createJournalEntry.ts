import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CreateJournalEntryInput, CreateJournalEntryResult } from '../types';

/** POST /api/accounting/journal-entries — posting requires balanced debits and credits. */
export function createJournalEntry(input: CreateJournalEntryInput): Promise<CreateJournalEntryResult> {
  return post<CreateJournalEntryResult>(`${endpoints.accounting}/journal-entries`, input, { auth: true });
}
