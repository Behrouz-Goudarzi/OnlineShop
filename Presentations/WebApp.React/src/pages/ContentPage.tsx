import { Link, useParams } from 'react-router-dom';
import { getPage } from '../api/resources/content/actions/getPage';
import { ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';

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
  if (!page.data) return null;

  return (
    <>
      <Seo
        title={page.data.seoTitle || `${page.data.title} | فروشگاه`}
        description={page.data.seoDescription || page.data.summary}
        image={page.data.coverImageUrl || null}
        type="article"
      />
      <article className="content-page">
        <header className="page-heading">
          <p className="eyebrow">اطلاعات فروشگاه</p>
          <h1>{page.data.title}</h1>
          {page.data.summary ? <p>{page.data.summary}</p> : null}
        </header>
        {page.data.coverImageUrl ? (
          <img className="content-cover" src={page.data.coverImageUrl} alt={page.data.title} loading="lazy" decoding="async" />
        ) : null}
        <div className="prose" dangerouslySetInnerHTML={{ __html: page.data.body }} />
      </article>
    </>
  );
}
