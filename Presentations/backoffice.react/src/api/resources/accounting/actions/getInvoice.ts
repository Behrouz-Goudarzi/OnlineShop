import { get } from '../../../client';
import type { InvoiceDetail } from '../types';

/** GET /api/invoices/{id} — one invoice with its lines and per-line tax. */
export function getInvoice(invoiceId: string, signal?: AbortSignal): Promise<InvoiceDetail> {
  return get<InvoiceDetail>(`api/invoices/${invoiceId}`, { auth: true, signal });
}
