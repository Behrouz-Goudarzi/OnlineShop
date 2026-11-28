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

export interface InvoiceListRow {
  id: string;
  number: string;
  fiscalYear: number;
  orderId: string;
  customerName: string;
  total: number;
  currency: string;
  issuedAt: string;
}

export interface InvoiceLineRow {
  productId: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineDiscount: number;
  taxRate: number;
  taxAmount: number;
  lineTotal: number;
}

export interface InvoiceDetail extends InvoiceListRow {
  kind: string;
  status: string;
  subtotal: number;
  discount: number;
  shipping: number;
  tax: number;
  lines: InvoiceLineRow[];
}

export interface FiscalPeriodRow {
  id: string;
  year: number;
  start: string;
  end: string;
  isClosed: boolean;
  closedAt: string | null;
}

export interface PostingFailureRow {
  id: string;
  invoiceId: string;
  orderId: string;
  reason: string;
  createdAt: string;
  resolvedAt: string | null;
}

export interface PostingMismatchRow {
  invoiceId: string;
  number: string;
  orderId: string;
  customerName: string;
  total: number;
  issuedAt: string;
}

export interface PostingReconciliation {
  postingFailures: number;
  invoicesWithoutPosting: number;
  failures: PostingFailureRow[];
  mismatches: PostingMismatchRow[];
}
