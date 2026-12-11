import { Link, useParams } from 'react-router-dom';
import { getPage } from '../api/resources/content/actions/getPage';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { articleSchema, breadcrumbSchema } from '../lib/schema';
import { mediaUrl } from '../lib/site';
import { contentPath } from '../lib/publicPaths';
import { sanitizeHtml } from '../lib/sanitizeHtml';
import { NotFoundPage } from './NotFoundPage';

export function ContentPage() {
  const { slug = '' } = useParams();
  const page = useAsync((signal) => getPage(slug, signal), [slug]);

  if (page.loading) return <PageSkeleton rows={4} />;
  if (page.error) {
    return (
      <>
        <ErrorState message={page.error} onRetry={page.reload} />
        <p className="muted"><Link className="text-link" to="/">بازگشت به خانه</Link></p>
      </>
    );
  }
  // D2: a missing slug is a friendly not-found page, not a blank screen.
  if (!page.data) return <NotFoundPage />;

  const path = contentPath(page.data.kind, page.data.slug);
  const crumbs = [
    { name: 'خانه', path: '/' },
    { name: page.data.title, path }
  ];

  return (
    <>
      <Seo
        title={page.data.seoTitle || `${page.data.title} | فروشگاه`}
        description={page.data.seoDescription || page.data.summary}
        image={mediaUrl(page.data.coverImageUrl) || null}
        type="article"
        canonicalPath={path}
        publishedTime={page.data.publishedAt ?? null}
        jsonLd={[
          articleSchema({ title: page.data.title, summary: page.data.summary, path, image: page.data.coverImageUrl }),
          breadcrumbSchema(crumbs)
        ]}
      />
      <Breadcrumbs items={crumbs} />
      <article className="content-page">
        <header className="page-heading">
          <p className="eyebrow">اطلاعات فروشگاه</p>
          <h1>{page.data.title}</h1>
          {page.data.summary ? <p>{page.data.summary}</p> : null}
        </header>
        {page.data.coverImageUrl ? (
          <img className="content-cover" src={mediaUrl(page.data.coverImageUrl)} alt={page.data.title} loading="lazy" decoding="async" />
        ) : null}
        <div className="prose" dangerouslySetInnerHTML={{ __html: sanitizeHtml(page.data.body) }} />
      </article>
    </>
  );
}
