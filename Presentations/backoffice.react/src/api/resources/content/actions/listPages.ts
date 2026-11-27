import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ContentPageItem } from '../types';

/** GET /api/admin/content/pages — newest updated first. */
export function listPages(signal?: AbortSignal): Promise<ContentPageItem[]> {
  return get<ContentPageItem[]>(`${endpoints.content}/pages`, { auth: true, signal });
}
