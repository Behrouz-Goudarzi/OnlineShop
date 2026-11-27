import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { StoryInput, StoryItem } from '../types';

/** POST /api/admin/stories — creates a draft story with its slides and product links. */
export function createStory(input: StoryInput): Promise<StoryItem> {
  return post<StoryItem>(endpoints.stories, input, { auth: true });
}
