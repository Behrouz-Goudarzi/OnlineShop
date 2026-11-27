import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { ContentPageInput, ContentPageItem } from '../types';

/** POST /api/admin/content/pages — creates a draft page. */
export function createPage(input: ContentPageInput): Promise<ContentPageItem> {
  return post<ContentPageItem>(`${endpoints.content}/pages`, input, { auth: true });
}
