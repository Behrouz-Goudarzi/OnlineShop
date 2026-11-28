import { download } from '../../../client';

/** GET /api/invoices/{id}/pdf — the invoice of one of the customer's own paid orders. */
export function downloadInvoicePdf(invoiceId: string): Promise<Blob> {
  return download(`api/invoices/${invoiceId}/pdf`, { auth: true });
}
