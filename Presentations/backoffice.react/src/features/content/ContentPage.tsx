import { useCallback, useEffect, useState } from 'react';
import { FileText, Images, RefreshCw } from 'lucide-react';
import { listPages } from '../../api/resources/content/actions/listPages';
import { listStories } from '../../api/resources/content/actions/listStories';
import type { ContentPageItem, StoryItem } from '../../api/resources/content/types';
import { PagesPanel } from './PagesPanel';
import { StoriesPanel } from './StoriesPanel';
import styles from './ContentPage.module.css';

type TabId = 'pages' | 'stories';

const tabs: Array<{ id: TabId; label: string; icon: typeof FileText }> = [
  { id: 'pages', label: 'صفحه‌ها', icon: FileText },
  { id: 'stories', label: 'استوری‌ها', icon: Images }
];

export function ContentPage() {
  const [tab, setTab] = useState<TabId>('pages');
  const [pages, setPages] = useState<ContentPageItem[]>([]);
  const [stories, setStories] = useState<StoryItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    Promise.all([listPages(controller.signal), listStories(controller.signal)])
      .then(([pageRows, storyRows]) => {
        setPages(pageRows);
        setStories(storyRows);
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری محتوا انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>محتوا و استوری</h1>
          <p>صفحه‌های ثابت، مقاله‌ها و استوری‌های دستور پخت با رسانه و محصولات پیشنهادی.</p>
        </div>
        <button type="button" className="button button-secondary" onClick={refresh}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </header>

      <div className={styles.tabs} role="tablist" aria-label="بخش‌های محتوا">
        {tabs.map((item) => {
          const Icon = item.icon;
          const selected = tab === item.id;
          return (
            <button
              key={item.id}
              type="button"
              role="tab"
              id={`content-tab-${item.id}`}
              aria-selected={selected}
              aria-controls="content-panel"
              className={`${styles.tab} ${selected ? styles.tabActive : ''}`}
              onClick={() => setTab(item.id)}
            >
              <Icon aria-hidden="true" />
              {item.label}
            </button>
          );
        })}
      </div>

      <div id="content-panel" role="tabpanel" aria-labelledby={`content-tab-${tab}`}>
        {tab === 'pages' ? (
          <PagesPanel pages={pages} loading={loading} error={error} onChanged={refresh} />
        ) : (
          <StoriesPanel stories={stories} loading={loading} error={error} onChanged={refresh} />
        )}
      </div>
    </div>
  );
}
