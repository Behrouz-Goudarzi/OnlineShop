import { get } from '../../../client';
import { endpoints } from '../../../config';
import { ApiError } from '../../../errors';
import type { ContentPageModel } from '../../../types';

/**
 * GET /api/content/pages/{slug} — a published content page.
 * A 404 means the slug was never published or has been removed, so it resolves to null and the
 * page renders its friendly not-found view. Every other failure still reaches the caller.
 */
export function getPage(slug: string, signal?: AbortSignal): Promise<ContentPageModel | null> {
  return get<ContentPageModel>(`${endpoints.content}/pages/${encodeURIComponent(slug)}`, { signal }).catch(
    (error: unknown) => {
      if (error instanceof ApiError && error.isNotFound) return null;
      throw error;
    }
  );
}
