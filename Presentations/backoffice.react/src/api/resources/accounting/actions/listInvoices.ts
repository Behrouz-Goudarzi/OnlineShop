import { get } from '../../../client';
import type { InvoiceListRow } from '../types';

/** GET /api/invoices — newest first; `orderId` narrows it to one order. */
export function listInvoices(orderId?: string, signal?: AbortSignal): Promise<InvoiceListRow[]> {
  return get<InvoiceListRow[]>('api/invoices', { auth: true, signal, query: { orderId } });
}
