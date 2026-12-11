import type { Category } from '../api/types';

/** Public category URLs use the catalog's stable, human-readable slug. */
export function categoryPath(category: Pick<Category, 'slug'>): string {
  return `/categories/${encodeURIComponent(category.slug)}`;
}

/** ContentKind values from the public content API. */
export function contentPath(kind: number, slug: string): string {
  const section = kind === 2 ? 'blog' : kind === 3 ? 'news' : kind === 4 ? 'magazine' : 'pages';
  return `/${section}/${encodeURIComponent(slug)}`;
}
