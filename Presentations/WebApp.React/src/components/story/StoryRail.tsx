import { Link } from 'react-router-dom';
import type { StorySummary } from '../../api/types';

// skill: card-layout-system - a rail of story covers; one loud element per circle (the cover).
export function StoryRail({ stories, title = 'داستان‌های آشپزی' }: { stories: StorySummary[]; title?: string }) {
  if (stories.length === 0) return null;

  return (
    <section className="section story-rail" aria-labelledby="story-rail-heading">
      <div className="section-heading">
        <h2 id="story-rail-heading">{title}</h2>
        <span className="muted">دستور پخت گام‌به‌گام</span>
      </div>
      <ul className="story-rail-track">
        {stories.map((story) => (
          <li key={story.id}>
            <Link to={`/stories/${encodeURIComponent(story.slug)}`} className="story-bubble">
              <span className="story-bubble-ring">
                {story.coverImageUrl ? (
                  <img src={story.coverImageUrl} alt="" loading="lazy" decoding="async" width={72} height={72} />
                ) : (
                  <span aria-hidden="true">🍲</span>
                )}
              </span>
              <span className="story-bubble-title">{story.title}</span>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  );
}
