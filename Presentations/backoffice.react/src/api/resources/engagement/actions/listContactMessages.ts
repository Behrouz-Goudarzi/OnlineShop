import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ContactMessageItem } from '../types';

/** GET /api/admin/contact/messages?handled=true|false — the API returns the latest 200. */
export function listContactMessages(handled?: boolean, signal?: AbortSignal): Promise<ContactMessageItem[]> {
  return get<ContactMessageItem[]>(endpoints.contactMessages, {
    auth: true,
    query: { handled: handled === undefined ? undefined : String(handled) },
    signal
  });
}
