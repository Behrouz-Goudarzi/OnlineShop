import { describe, expect, it, vi } from 'vitest';
import type { Product, StoryDetail } from '../api/types';
import { productSchema, recipeSchema } from './schema';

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

function productWithUnitPrice(overrides: Partial<Product>): Product {
  return {
    id: 'product-1',
    name: 'محصول آزمایشی',
    categoryId: 'category-1',
    unit: 'بسته',
    price: 100000,
    currency: 'IRR',
    imageUrl: '',
    description: 'توضیح',
    available: true,
    quantityPolicy: { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 20 },
    ...overrides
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

  it('keeps VideoObject facts stable and omits an undocumented upload date', () => {
    const videoStory = storyWithCaptions([]);
    videoStory.slides = [{
      id: 'video-1',
      kind: 'Video',
      mediaUrl: 'https://media.example/video.mp4',
      durationSeconds: 12,
      sortOrder: 0
    }];

    vi.useFakeTimers();
    try {
      vi.setSystemTime(new Date('2024-01-01T00:00:00.000Z'));
      const first = recipeSchema(videoStory, []);
      vi.setSystemTime(new Date('2025-01-01T00:00:00.000Z'));
      const second = recipeSchema(videoStory, []);

      expect(second).toEqual(first);
      expect(first.video).toMatchObject({ '@type': 'VideoObject', contentUrl: 'https://media.example/video.mp4' });
      expect(Object.hasOwn(first.video as object, 'uploadDate')).toBe(false);
      const withoutVideo = recipeSchema(storyWithCaptions([]), []);
      expect(Object.hasOwn(withoutVideo, 'video')).toBe(false);
    } finally {
      vi.useRealTimers();
    }
  });
});

describe('productSchema Offer facts', () => {
  it('uses the displayed unit price before currency conversion and omits an undocumented validity date', () => {
    const fixtures: Array<{ product: Product; price: number; priceCurrency: string }> = [
      {
        product: productWithUnitPrice({ price: 100000, pricePerKilogram: 245000, currency: 'IRR', quantityPolicy: { byWeight: true, minimumQuantity: 100, step: 100, maximumQuantity: 5000 } }),
        price: 245000,
        priceCurrency: 'IRR'
      },
      {
        product: productWithUnitPrice({ price: 180000, pricePerKilogram: null, currency: 'IRR', quantityPolicy: { byWeight: true, minimumQuantity: 100, step: 100, maximumQuantity: 5000 } }),
        price: 180000,
        priceCurrency: 'IRR'
      },
      {
        product: productWithUnitPrice({ price: 11000, pricePerUnit: 14500, currency: 'IRR' }),
        price: 14500,
        priceCurrency: 'IRR'
      },
      {
        product: productWithUnitPrice({ price: 9200, currency: 'IRR' }),
        price: 9200,
        priceCurrency: 'IRR'
      },
      {
        product: productWithUnitPrice({ price: 100000, pricePerKilogram: 245000, currency: 'TOM', quantityPolicy: { byWeight: true, minimumQuantity: 100, step: 100, maximumQuantity: 5000 } }),
        price: 2450000,
        priceCurrency: 'IRR'
      }
    ];

    for (const fixture of fixtures) {
      const { offers } = productSchema(fixture.product, { path: `/products/${fixture.product.id}` }) as { offers: Record<string, unknown> };
      expect({ price: offers.price, priceCurrency: offers.priceCurrency, hasPriceValidUntil: Object.hasOwn(offers, 'priceValidUntil') }).toEqual({
        price: fixture.price,
        priceCurrency: fixture.priceCurrency,
        hasPriceValidUntil: false
      });
    }
  });
});
