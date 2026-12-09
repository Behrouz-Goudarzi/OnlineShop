import { useEffect, useMemo, useRef } from 'react';
import { useParams } from 'react-router-dom';
import { getStory } from '../api/resources/stories/actions/getStory';
import { useStoryViewer } from '../components/story/StoryViewerProvider';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { breadcrumbSchema, recipeSchema } from '../lib/schema';
import { StoriesPage } from './StoriesPage';

/**
 * A shared story address (/stories/{slug}) opens the same full-screen player over the
 * story index, so a link from Instagram or Telegram lands straight in the story while
 * the recipe text and structured data stay crawlable.
 */
export function StoryRoute() {
  const { slug = '' } = useParams();
  const { open } = useStoryViewer();
  const story = useAsync((signal) => getStory(slug, signal), [slug]);

  // Only the slug decides which story is open; a new `open` callback must not reopen it.
  const openRef = useRef(open);
  openRef.current = open;
  useEffect(() => {
    if (slug) openRef.current(slug);
  }, [slug]);

  const data = story.data;
  const path = `/stories/${encodeURIComponent(slug)}`;
  const crumbs = useMemo(
    () => [
      { name: 'خانه', path: '/' },
      { name: 'دستور پخت‌ها', path: '/stories' },
      { name: data?.title ?? 'داستان آشپزی', path }
    ],
    [data?.title, path]
  );
  const jsonLd = useMemo(
    () => (data ? [recipeSchema(data, []), breadcrumbSchema(crumbs)] : null),
    [data, crumbs]
  );

  return (
    <>
      <StoriesPage includeSeo={false} />
      {data ? (
        <Seo
          title={`دستور پخت ${data.title} | داستان آشپزی`}
          description={data.summary ?? `${data.title} — دستور پخت گام‌به‌گام همراه با پکیج مواد اولیه.`}
          image={data.coverImageUrl ?? null}
          type="article"
          jsonLd={jsonLd}
          canonicalPath={path}
          keywords={[data.title, 'دستور پخت', 'آشپزی ایرانی']}
        />
      ) : null}
    </>
  );
}
