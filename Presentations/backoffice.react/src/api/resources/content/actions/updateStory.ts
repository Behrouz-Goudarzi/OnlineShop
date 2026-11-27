import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { StoryInput, StoryItem } from '../types';

/** PUT /api/admin/stories/{id} — replaces slides, order and product links. */
export function updateStory(id: string, input: StoryInput): Promise<StoryItem> {
  return put<StoryItem>(`${endpoints.stories}/${id}`, input, { auth: true });
}
