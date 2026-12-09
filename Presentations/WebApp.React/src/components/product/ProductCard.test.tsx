import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import type { Product, StorySummary } from '../../api/types';
import { ProductCard } from './ProductCard';

const state = vi.hoisted(() => ({ add: vi.fn(), busy: false, cart: { items: [] as { product: { id: string }; quantity: number }[] }, open: vi.fn(), stories: [] as StorySummary[] }));
vi.mock('../../state/CartProvider', () => ({ useCart: () => ({ ...state, add: state.add }) }));
vi.mock('../../hooks/useProductStories', () => ({ useProductStories: () => state.stories }));
vi.mock('../story/StoryViewerProvider', () => ({ useStoryViewer: () => ({ open: state.open }) }));
vi.mock('../ui/ImageActions', () => ({ ImageActions: () => <span /> }));

const product: Product = {
  id: 'beans-1', slug: 'adas-sorkh', name: 'عدس قرمز', categoryId: 'legumes', unit: 'گرم', price: 80000, currency: 'TOM',
  imageUrl: '', description: '', available: true, stockQuantity: 5000,
  quantityPolicy: { byWeight: true, minimumQuantity: 250, step: 250, maximumQuantity: 5000, discountTiers: [{ minimumQuantity: 1000, percent: 5 }, { minimumQuantity: 2000, percent: 10 }] }
};
const story: StorySummary = { id: 'story-1', slug: 'adaas', title: 'آش عدس', slideCount: 4, productIds: ['beans-1'], sortOrder: 1 };

describe('ProductCard', () => {
  beforeEach(() => { state.add.mockReset().mockResolvedValue('added'); state.open.mockReset(); state.busy = false; state.cart = { items: [] }; state.stories = [story]; });
  afterEach(cleanup);

  it('adds the configured minimum pack and shows real discount tiers', async () => {
    render(<MemoryRouter><ProductCard product={product} /></MemoryRouter>);
    expect(screen.getByText('بسته: ۲۵۰ گرم')).toBeTruthy();
    expect(screen.getByText('۱ کیلوگرم: ۵٪')).toBeTruthy();
    fireEvent.click(screen.getByRole('button', { name: /افزودن ۲۵۰ گرم/ }));
    expect(state.add).toHaveBeenCalledWith(product, 250);
    expect(await screen.findByRole('status')).toBeTruthy();
  });

  it('opens the existing story viewer with the product story list', () => {
    render(<MemoryRouter><ProductCard product={product} /></MemoryRouter>);
    fireEvent.click(screen.getByRole('button', { name: 'دیدن استوری آش عدس' }));
    expect(state.open).toHaveBeenCalledWith('adaas', { list: [story] });
  });

  it('links both product-card entry points to the public product slug', () => {
    render(<MemoryRouter><ProductCard product={product} /></MemoryRouter>);

    expect(screen.getAllByRole('link', { name: 'عدس قرمز' }).map((link) => link.getAttribute('href')))
      .toEqual(['/products/adas-sorkh', '/products/adas-sorkh']);
  });

  it('hides quick add while in cart and disables increments beyond remaining stock', () => {
    state.cart = { items: [{ product: { id: 'beans-1' }, quantity: 4800 }] };
    render(<MemoryRouter><ProductCard product={product} /></MemoryRouter>);
    expect(screen.queryByRole('button', { name: /افزودن/ })).toBeNull();
    expect((screen.getByRole('button', { name: 'افزایش عدس قرمز در سبد' }) as HTMLButtonElement).disabled).toBe(true);
  });
});
