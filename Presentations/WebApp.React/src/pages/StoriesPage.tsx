import { Link } from 'react-router-dom';
import { listStories } from '../api/resources/stories/actions/listStories';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { breadcrumbSchema, collectionPageSchema } from '../lib/schema';

const crumbs = [
  { name: 'خانه', path: '/' },
  { name: 'داستان‌های آشپزی', path: '/stories' }
];

/** The crawlable index of every published recipe story. */
export function StoriesPage() {
  const stories = useAsync((signal) => listStories(signal), []);

  return (
    <>
      <Seo
        title="داستان‌های آشپزی و دستور پخت | فروشگاه"
        description="دستور پخت گام‌به‌گام غذاهای ایرانی با تصویر و ویدئو؛ در پایان هر داستان، پکیج مواد اولیه را یک‌جا به سبد خرید اضافه کنید."
        canonicalPath="/stories"
        jsonLd={[
          collectionPageSchema({
            name: 'داستان‌های آشپزی',
            description: 'دستور پخت گام‌به‌گام همراه با پکیج مواد اولیه.',
            path: '/stories'
          }),
          breadcrumbSchema(crumbs),
          {
            '@context': 'https://schema.org',
            '@type': 'ItemList',
            name: 'داستان‌های آشپزی',
            itemListElement: (stories.data ?? []).map((story, index) => ({
              '@type': 'ListItem',
              position: index + 1,
              name: story.title,
              url: `/stories/${encodeURIComponent(story.slug)}`
            }))
          }
        ]}
      />

      <Breadcrumbs items={crumbs} />

      <header className="page-heading">
        <p className="eyebrow">آشپزخانهٔ فروشگاه</p>
        <h1>داستان‌های آشپزی</h1>
        <p className="answer-summary">
          هر داستان یک غذا را مرحله‌به‌مرحله نشان می‌دهد و در پایان، همهٔ مواد لازم را به‌صورت یک پکیج قابل
          افزودن به سبد خرید پیشنهاد می‌کند.
        </p>
      </header>

      {stories.loading ? <PageSkeleton rows={3} /> : null}
      {stories.error ? <ErrorState message={stories.error} onRetry={stories.reload} /> : null}
      {stories.data && stories.data.length === 0 ? (
        <EmptyState title="هنوز داستانی منتشر نشده است." description="به‌زودی دستور پخت‌های تازه اضافه می‌شود." />
      ) : null}

      {stories.data && stories.data.length > 0 ? (
        <ul className="story-index">
          {stories.data.map((story) => (
            <li key={story.id}>
              <Link to={`/stories/${encodeURIComponent(story.slug)}`} className="story-index-card">
                {story.coverImageUrl ? (
                  <img src={story.coverImageUrl} alt={story.title} loading="lazy" decoding="async" width={320} height={200} />
                ) : (
                  <span className="story-index-fallback" aria-hidden="true">🍲</span>
                )}
                <div>
                  <h2>{story.title}</h2>
                  {story.summary ? <p>{story.summary}</p> : null}
                  <small className="muted">
                    {story.slideCount} گام · {story.productIds.length} مادهٔ اولیه
                  </small>
                </div>
              </Link>
            </li>
          ))}
        </ul>
      ) : null}
    </>
  );
}
