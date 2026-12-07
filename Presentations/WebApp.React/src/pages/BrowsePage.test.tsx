import { cleanup, render, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { listProducts } from '../api/resources/catalog/actions/listProducts';
import { BrowsePage } from './BrowsePage';

vi.mock('../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../api/resources/catalog/actions/listCategories', () => ({ listCategories: vi.fn().mockResolvedValue([]) }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));
vi.mock('../components/ui/CategoryChips', () => ({ CategoryChips: () => null }));

const listProductsMock = vi.mocked(listProducts);

describe('BrowsePage page query', () => {
  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it.each([
    ['fractional page', '/search?page=1.5'],
    ['infinite page', '/search?page=Infinity'],
    ['zero page', '/search?page=0'],
    ['missing page', '/search']
  ])('requests page 1 for %s', async (_description, entry) => {
    listProductsMock.mockResolvedValue({ items: [], totalCount: 0 });
    render(<MemoryRouter initialEntries={[entry]}><BrowsePage /></MemoryRouter>);

    await waitFor(() => expect(listProductsMock).toHaveBeenCalled());
    expect(listProductsMock.mock.calls[0]?.[0]?.page).toBe(1);
  });

  it('preserves a valid page and search query', async () => {
    listProductsMock.mockResolvedValue({ items: [], totalCount: 0 });
    render(<MemoryRouter initialEntries={['/search?q=%D8%A8%D8%B1%D9%86%D8%AC&page=2']}><BrowsePage /></MemoryRouter>);

    await waitFor(() => expect(listProductsMock).toHaveBeenCalled());
    expect(listProductsMock.mock.calls[0]?.[0]).toMatchObject({ search: 'برنج', page: 2 });
  });
});
