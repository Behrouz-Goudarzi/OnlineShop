import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ArticlePage } from '../../../types';

export interface ArticleQuery {
  /** ContentKind: 2 = Blog, 3 = News, 4 = Magazine. Omit for every article kind. */
  kind?: number;
  page?: number;
  pageSize?: number;
}

/** GET /api/content/articles — published articles, public and paged. */
export function listArticles(query: ArticleQuery = {}, signal?: AbortSignal): Promise<ArticlePage> {
  return get<ArticlePage>(endpoints.articles, {
    signal,
    query: { kind: query.kind, page: query.page, pageSize: query.pageSize }
  });
}
