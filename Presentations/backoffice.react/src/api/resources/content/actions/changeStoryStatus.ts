import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { StoryItem } from '../types';

export type StoryStatusCommand = 'publish' | 'archive';

/** POST /api/admin/stories/{id}/{publish|archive}. */
export function changeStoryStatus(id: string, command: StoryStatusCommand): Promise<StoryItem> {
  return post<StoryItem>(`${endpoints.stories}/${id}/${command}`, undefined, { auth: true });
}
