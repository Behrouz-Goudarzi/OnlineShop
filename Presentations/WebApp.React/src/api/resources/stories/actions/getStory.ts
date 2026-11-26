import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { StoryDetail } from '../../../types';

/** GET /api/stories/{slug} — one story with its frames and recommended products. */
export function getStory(slug: string, signal?: AbortSignal): Promise<StoryDetail> {
  return get<StoryDetail>(`${endpoints.stories}/${encodeURIComponent(slug)}`, { signal });
}
