import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { OrderNoteResult } from '../types';

/** POST /api/orders/{id}/notes — an append-only admin note that also appears in the timeline. */
export function addOrderNote(orderId: string, text: string): Promise<OrderNoteResult> {
  return post<OrderNoteResult>(`${endpoints.orders}/${orderId}/notes`, { text }, { auth: true });
}
