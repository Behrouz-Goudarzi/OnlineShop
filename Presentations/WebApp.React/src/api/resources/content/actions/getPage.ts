import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ContentPageModel } from '../../../types';

/** GET /api/content/pages/{slug} — a published content page. */
export function getPage(slug: string, signal?: AbortSignal): Promise<ContentPageModel> {
  return get<ContentPageModel>(`${endpoints.content}/pages/${encodeURIComponent(slug)}`, { signal });
}
