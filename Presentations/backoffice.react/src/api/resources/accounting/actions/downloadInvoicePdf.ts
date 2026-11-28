import { download } from '../../../client';

/** GET /api/invoices/{id}/pdf — the printable invoice, rendered server-side with the Persian font. */
export function downloadInvoicePdf(invoiceId: string): Promise<Blob> {
  return download(`api/invoices/${invoiceId}/pdf`, { auth: true });
}
