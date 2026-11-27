import { Link } from 'react-router-dom';
import type { StorySummary } from '../../api/types';
import { Icon } from '../../icons/Icon';
import { mediaUrl } from '../../lib/site';
import { storyPath, useStoryViewer } from './StoryViewerProvider';

/**
 * skill: card-layout-system - story covers as vertical 9:16 cards in a horizontal
 * slider with a hidden scrollbar. Tapping a card opens the full-screen player in place;
 * the anchor keeps every story crawlable and shareable when JavaScript is off.
 */
export function StoryRail({ stories, title = 'داستان‌های آشپزی' }: { stories: StorySummary[]; title?: string }) {
  const viewer = useStoryViewer();
  if (stories.length === 0) return null;

  return (
    <section className="section story-rail" aria-labelledby="story-rail-heading">
      <div className="section-heading">
        <h2 id="story-rail-heading">{title}</h2>
        <Link className="text-link" to="/stories">
          همهٔ استوری‌ها
        </Link>
      </div>
      <ul className="story-rail-track" aria-label="استوری‌ها؛ با کشیدن به کنار ورق بزنید">
        {stories.map((story) => (
          <li key={story.id}>
            <a
              className="story-card"
              href={storyPath(story.slug)}
              onClick={(event) => {
                if (event.metaKey || event.ctrlKey || event.shiftKey || event.button !== 0) return;
                event.preventDefault();
                viewer.open(story.slug, { list: stories });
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
                <small>{story.slideCount} گام · پکیج مواد اولیه</small>
              </span>
            </a>
          </li>
        ))}
      </ul>
    </section>
  );
}
