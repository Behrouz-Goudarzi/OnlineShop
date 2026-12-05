import { describe, expect, it } from 'vitest';
import type { StoryDetail } from '../api/types';
import { recipeSchema } from './schema';

function storyWithCaptions(captions: Array<string | null | undefined>): StoryDetail {
  return {
    id: 'story-1',
    slug: 'test-recipe',
    title: 'دستور آزمایشی',
    summary: 'خلاصه',
    slideCount: captions.length,
    productIds: [],
    sortOrder: 1,
    status: 'Published',
    statusTitle: 'منتشرشده',
    slides: captions.map((caption, index) => ({
      id: `slide-${index + 1}`,
      kind: 'Image',
      mediaUrl: `/slide-${index + 1}.jpg`,
      caption,
      durationSeconds: 5,
      sortOrder: index
    }))
  };
}

describe('recipeSchema', () => {
  it('publishes only captioned steps and omits recipeInstructions when no caption is documented', () => {
    const populated = recipeSchema(storyWithCaptions(['مرحلهٔ اول', '  ', 'مرحلهٔ دوم']), []);
    expect(populated.recipeInstructions).toEqual([
      expect.objectContaining({ position: 1, text: 'مرحلهٔ اول' }),
      expect.objectContaining({ position: 2, text: 'مرحلهٔ دوم' })
    ]);

    const empty = recipeSchema(storyWithCaptions([' ', null]), []);
    expect(Object.hasOwn(empty, 'recipeInstructions')).toBe(false);
    expect(empty.name).toBe('دستور آزمایشی');
  });
});
