import { cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { listArticles } from '../api/resources/articles/actions/listArticles';
import type { ArticlePage } from '../api/types';
import { ArticlesPage } from './ArticlesPage';

vi.mock('../api/resources/articles/actions/listArticles', () => ({ listArticles: vi.fn() }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));

const listArticlesMock = vi.mocked(listArticles);

describe('ArticlesPage article links', () => {
  beforeEach(() => {
    const page: ArticlePage = {
      items: [{
        id: 'article-1',
        title: 'Keeping pantry staples fresh',
        slug: 'pantry-staples-fresh',
        kind: 2,
        body: '<p>Fixture body</p>',
        summary: 'A short storage guide.',
        coverImageUrl: null,
        status: 1,
        updatedAt: '2026-12-08T00:00:00Z',
        placement: 0,
        isFeatured: false,
        sortOrder: 0
      }],
      totalCount: 1,
      page: 1,
      pageSize: 24
    };
    listArticlesMock.mockResolvedValue(page);
  });

  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('keeps a readable title link to the article when the card has no image', async () => {
    render(<MemoryRouter><ArticlesPage /></MemoryRouter>);

    const articleLink = await screen.findByRole('link', { name: /Keeping pantry staples fresh/ });
    const card = articleLink.closest('li');
    expect(card).not.toBeNull();
    expect(within(card!).getByRole('link', { name: /Keeping pantry staples fresh/ })).toBe(articleLink);
    expect(within(card!).queryByRole('img')).toBeNull();
    expect(articleLink.getAttribute('href')).toBe('/pages/pantry-staples-fresh');
    expect(listArticlesMock).toHaveBeenCalledWith({ pageSize: 24 }, expect.any(AbortSignal));
  });
});
