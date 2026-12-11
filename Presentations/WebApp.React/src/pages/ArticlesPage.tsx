import { Link } from 'react-router-dom';
import { listArticles } from '../api/resources/articles/actions/listArticles';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { breadcrumbSchema, collectionPageSchema } from '../lib/schema';
import { mediaUrl } from '../lib/site';
import { contentPath } from '../lib/publicPaths';

const crumbs = [
  { name: 'خانه', path: '/' },
  { name: 'مقالات', path: '/articles' }
];

/** How many published articles the index asks for in one request. */
const PAGE_SIZE = 24;

/** The crawlable index of every published article and magazine entry. */
export function ArticlesPage() {
  const articles = useAsync((signal) => listArticles({ pageSize: PAGE_SIZE }, signal), []);
  const items = articles.data?.items ?? [];

  return (
    <>
      <Seo
        title="مقالات و راهنمای خرید | فروشگاه"
        description="مقاله‌ها و راهنماهای فروشگاه دربارهٔ نگهداری حبوبات و خشکبار، پخت غذاهای ایرانی و انتخاب مواد اولیه."
        canonicalPath="/articles"
        jsonLd={[
          collectionPageSchema({
            name: 'مقالات فروشگاه',
            description: 'مقاله‌ها و راهنماهای خرید، نگهداری و پخت.',
            path: '/articles'
          }),
          breadcrumbSchema(crumbs),
          ...(items.length > 0
            ? [
                {
                  '@context': 'https://schema.org',
                  '@type': 'ItemList',
                  name: 'مقالات فروشگاه',
                  itemListElement: items.map((article, index) => ({
                    '@type': 'ListItem',
                    position: index + 1,
                    name: article.title,
                    url: contentPath(article.kind, article.slug)
                  }))
                }
              ]
            : [])
        ]}
      />

      <Breadcrumbs items={crumbs} />

      <header className="page-heading">
        <p className="eyebrow">خواندنی‌های فروشگاه</p>
        <h1>مقالات</h1>
        <p className="answer-summary">
          راهنماهای کوتاه دربارهٔ نگهداری حبوبات و خشکبار، شناخت ادویه‌ها و آماده‌کردن غذاهای ایرانی؛ هر مقاله
          به‌صورت یک صفحهٔ کامل باز می‌شود.
        </p>
      </header>

      {articles.loading ? <PageSkeleton rows={3} /> : null}
      {articles.error ? <ErrorState message={articles.error} onRetry={articles.reload} /> : null}
      {articles.data && items.length === 0 ? (
        <EmptyState title="هنوز مقاله‌ای منتشر نشده است." description="به‌زودی راهنماهای تازه اضافه می‌شود." />
      ) : null}

      {items.length > 0 ? (
        <ul className="about-sections">
          {items.map((article) => (
            <li key={article.id}>
              <Link to={contentPath(article.kind, article.slug)}>
                {article.coverImageUrl ? (
                  <img
                    src={mediaUrl(article.coverImageUrl)}
                    alt=""
                    loading="lazy"
                    decoding="async"
                    width={320}
                    height={200}
                  />
                ) : null}
                <strong>{article.title}</strong>
                {article.summary ? <p>{article.summary}</p> : null}
                {article.publishedAt ? (
                  <small className="muted">{new Date(article.publishedAt).toLocaleDateString('fa-IR')}</small>
                ) : null}
              </Link>
            </li>
          ))}
        </ul>
      ) : null}
    </>
  );
}
