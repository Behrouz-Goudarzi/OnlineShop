import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { ContentPageInput, ContentPageItem } from '../types';

/** PUT /api/admin/content/pages/{id} — replaces every editable field. */
export function updatePage(id: string, input: ContentPageInput): Promise<ContentPageItem> {
  return put<ContentPageItem>(`${endpoints.content}/pages/${id}`, input, { auth: true });
}
