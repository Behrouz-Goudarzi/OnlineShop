import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { StoryItem } from '../types';

/** GET /api/admin/stories — ordered by sort order, newest update first. */
export function listStories(signal?: AbortSignal): Promise<StoryItem[]> {
  return get<StoryItem[]>(endpoints.stories, { auth: true, signal });
}
