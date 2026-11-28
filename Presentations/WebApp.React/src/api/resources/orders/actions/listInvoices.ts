import { get } from '../../../client';

export interface CustomerInvoiceRow {
  id: string;
  number: string;
  fiscalYear: number;
  orderId: string;
  customerName: string;
  total: number;
  currency: string;
  issuedAt: string;
}

/** GET /api/invoices — the API filters by owner, so this only ever returns the caller's invoices. */
export function listInvoices(signal?: AbortSignal): Promise<CustomerInvoiceRow[]> {
  return get<CustomerInvoiceRow[]>('api/invoices', { auth: true, signal });
}
