import { act, cleanup, render, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import type { StoryDetail, StorySummary } from '../api/types';

const getStoryMock = vi.hoisted(() => vi.fn());
const listStoriesMock = vi.hoisted(() => vi.fn());

vi.mock('../api/resources/stories/actions/getStory', () => ({ getStory: getStoryMock }));
vi.mock('../api/resources/stories/actions/listStories', () => ({ listStories: listStoriesMock }));
vi.mock('../components/story/StoryViewerProvider', () => ({
  useStoryViewer: () => ({ open: vi.fn() }),
  storyPath: (slug: string) => `/stories/${encodeURIComponent(slug)}`
}));
vi.mock('../state/SiteProvider', () => ({ useSite: () => ({ settings: null, loading: false }) }));

import { StoryRoute } from './StoryRoute';

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((done) => {
    resolve = done;
  });
  return { promise, resolve };
}

function summary(slug: string): StorySummary {
  return {
    id: `story-${slug}`,
    slug,
    title: `SEO_CONTROL_${slug}_7F3A`,
    slideCount: 1,
    productIds: [],
    sortOrder: 1
  };
}

function detail(slug: string): StoryDetail {
  return {
    ...summary(slug),
    status: 'Published',
    statusTitle: 'Published',
    slides: []
  };
}

function canonicalPaths(): Array<string | null> {
  return Array.from(document.head.querySelectorAll<HTMLLinkElement>('link[rel="canonical"]')).map((link) => {
    const href = link.href;
    return href ? new URL(href).pathname : null;
  });
}

function renderStoryRoute() {
  return render(
    <MemoryRouter initialEntries={['/stories/B']}>
      <Routes>
        <Route path="/stories/:slug" element={<StoryRoute />} />
      </Routes>
    </MemoryRouter>
  );
}

describe('StoryRoute SEO transitions', () => {
  let originalHead = '';
  let originalTitle = '';

  beforeEach(() => {
    originalHead = document.head.innerHTML;
    originalTitle = document.title;
    getStoryMock.mockReset();
    listStoriesMock.mockReset();
  });

  afterEach(() => {
    cleanup();
    document.head.innerHTML = originalHead;
    document.title = originalTitle;
  });

  it('keeps story B canonical when the stories list resolves first', async () => {
    const list = deferred<StorySummary[]>();
    const story = deferred<StoryDetail>();
    listStoriesMock.mockReturnValue(list.promise);
    getStoryMock.mockReturnValue(story.promise);
    renderStoryRoute();
    await act(async () => {
      list.resolve([summary('B')]);
      await list.promise;
    });
    await act(async () => {
      story.resolve(detail('B'));
      await story.promise;
    });
    await waitFor(() => {
      expect(document.title).toContain('SEO_CONTROL_B_7F3A');
      expect(canonicalPaths()).toEqual(['/stories/B']);
    });
  });

  it('keeps story B canonical when its details resolve before the stories list', async () => {
    const list = deferred<StorySummary[]>();
    const story = deferred<StoryDetail>();
    listStoriesMock.mockReturnValue(list.promise);
    getStoryMock.mockReturnValue(story.promise);
    renderStoryRoute();

    await act(async () => {
      story.resolve(detail('B'));
      await story.promise;
    });
    await act(async () => {
      list.resolve([summary('B')]);
      await list.promise;
    });

    await waitFor(() => {
      expect(document.title).toContain('SEO_CONTROL_B_7F3A');
      expect(canonicalPaths()).toEqual(['/stories/B']);
    });
  });
});
