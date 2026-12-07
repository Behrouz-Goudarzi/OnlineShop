import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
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

  it('shows a successful empty list without a retry control', async () => {
    listArticlesMock.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 24 });
    render(<MemoryRouter><ArticlesPage /></MemoryRouter>);

    expect(await screen.findByRole('heading', { name: 'هنوز مقاله‌ای منتشر نشده است.' })).toBeTruthy();
    expect(screen.queryByRole('alert')).toBeNull();
    expect(screen.queryByRole('button', { name: 'تلاش دوباره' })).toBeNull();
  });

  it('shows a recoverable error and retry loads the article list', async () => {
    const article: ArticlePage['items'][number] = {
      id: 'article-after-retry',
      title: 'Guide after retry',
      slug: 'guide-after-retry',
      kind: 2,
      body: '<p>Fixture</p>',
      summary: 'Recovered guide.',
      coverImageUrl: null,
      status: 1,
      updatedAt: '2026-12-08T00:00:00Z',
      placement: 0,
      isFeatured: false,
      sortOrder: 0
    };
    listArticlesMock.mockRejectedValueOnce(new Error('temporary article list failure'))
      .mockResolvedValueOnce({ items: [article], totalCount: 1, page: 1, pageSize: 24 });
    render(<MemoryRouter><ArticlesPage /></MemoryRouter>);

    const alert = await screen.findByRole('alert');
    expect(within(alert).getByText('temporary article list failure')).toBeTruthy();
    expect(screen.queryByRole('heading', { name: 'هنوز مقاله‌ای منتشر نشده است.' })).toBeNull();
    const retry = within(alert).getByRole('button', { name: 'تلاش دوباره' });
    fireEvent.click(retry);

    expect(await screen.findByRole('link', { name: /Guide after retry/ })).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'تلاش دوباره' })).toBeNull();
    expect(listArticlesMock).toHaveBeenCalledTimes(2);
  });
});
