import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { ContactMessageItem } from '../types';

/** PUT /api/admin/contact/messages/{id} — mark a message handled or unhandled. */
export function handleContactMessage(id: string, handled: boolean): Promise<ContactMessageItem> {
  return put<ContactMessageItem>(`${endpoints.contactMessages}/${id}`, { handled }, { auth: true });
}
