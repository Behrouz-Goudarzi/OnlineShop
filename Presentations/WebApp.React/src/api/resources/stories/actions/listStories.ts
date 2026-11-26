import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { StorySummary } from '../../../types';

/** GET /api/stories — published recipe stories for the home rail. */
export function listStories(signal?: AbortSignal): Promise<StorySummary[]> {
  return get<StorySummary[]>(endpoints.stories, { signal });
}
