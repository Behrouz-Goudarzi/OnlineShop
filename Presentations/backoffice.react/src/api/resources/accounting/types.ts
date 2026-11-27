export interface AccountItem {
  id: string;
  code: string;
  name: string;
  type: string;
  parentId?: string | null;
}

export interface CreateAccountInput {
  code: string;
  name: string;
  type: number;
  parentId?: string | null;
}

export interface JournalLineInput {
  accountId: string;
  debit: number;
  credit: number;
  description?: string | null;
}

export interface CreateJournalEntryInput {
  date: string;
  description: string;
  lines: JournalLineInput[];
  post: boolean;
}

export interface CreateJournalEntryResult {
  id: string;
  status: string;
}

export interface TrialBalanceItem {
  accountId: string;
  code: string;
  name: string;
  type: string;
  debit: number;
  credit: number;
}
