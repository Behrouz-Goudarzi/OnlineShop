import { listStories } from '../api/resources/stories/actions/listStories';
import { storyPath, useStoryViewer } from '../components/story/StoryViewerProvider';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { Icon } from '../icons/Icon';
import { breadcrumbSchema, collectionPageSchema } from '../lib/schema';
import { mediaUrl } from '../lib/site';

const crumbs = [
  { name: 'خانه', path: '/' },
  { name: 'داستان‌های آشپزی', path: '/stories' }
];

/** The crawlable index of every published recipe story. */
export function StoriesPage({ includeSeo = true }: { includeSeo?: boolean } = {}) {
  const stories = useAsync((signal) => listStories(signal), []);
  const viewer = useStoryViewer();
  const items = stories.data ?? [];

  return (
    <>
      {includeSeo ? (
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
              itemListElement: items.map((story, index) => ({
                '@type': 'ListItem',
                position: index + 1,
                name: story.title,
                url: storyPath(story.slug)
              }))
            }
          ]}
        />
      ) : null}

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
          {items.map((story) => (
            <li key={story.id}>
              <a
                href={storyPath(story.slug)}
                className="story-card story-index-card"
                onClick={(event) => {
                  if (event.metaKey || event.ctrlKey || event.shiftKey || event.button !== 0) return;
                  event.preventDefault();
                  viewer.open(story.slug, { list: items });
                }}
              >
                {story.coverImageUrl ? (
                  <img src={mediaUrl(story.coverImageUrl)} alt="" loading="lazy" decoding="async" width={162} height={288} />
                ) : (
                  <span className="story-card-fallback" aria-hidden="true"><Icon name="Recipes" /></span>
                )}
                <span className="story-card-scrim" aria-hidden="true" />
                <span className="story-card-meta">
                  <strong>{story.title}</strong>
                  <small>
                    {story.slideCount} گام · {story.productIds.length} مادهٔ اولیه
                  </small>
                </span>
              </a>
            </li>
          ))}
        </ul>
      ) : null}
    </>
  );
}
