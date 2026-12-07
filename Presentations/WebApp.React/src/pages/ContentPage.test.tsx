import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { createMemoryRouter, MemoryRouter, Route, Routes, RouterProvider, useLocation } from 'react-router-dom';
import { ContentPage } from './ContentPage';

vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));

function CurrentPath() {
  return <output data-testid="current-path">{useLocation().pathname}</output>;
}

function renderContentPage() {
  return render(
    <MemoryRouter initialEntries={['/pages/missing-slug']}>
      <CurrentPath />
      <Routes>
        <Route path="/pages/:slug" element={<ContentPage />} />
        <Route path="/" element={<h1>Home route</h1>} />
        <Route path="/search" element={<h1>Search route</h1>} />
      </Routes>
    </MemoryRouter>
  );
}

describe('ContentPage request failures', () => {
  afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
  });

  it('treats the request layer 404 result as a missing page with a route out', async () => {
    const fetchMock = vi.fn().mockResolvedValue(new Response(null, { status: 404 }));
    vi.stubGlobal('fetch', fetchMock);
    renderContentPage();

    expect(await screen.findByRole('heading', { name: 'این صفحه پیدا نشد' })).toBeTruthy();
    const homeLink = screen.getByRole('link', { name: 'بازگشت به خانه' });
    expect(homeLink.getAttribute('href')).toBe('/');
    fireEvent.click(homeLink);

    expect(await screen.findByRole('heading', { name: 'Home route' })).toBeTruthy();
    expect(screen.getByTestId('current-path').textContent).toBe('/');
    expect(fetchMock).toHaveBeenCalledTimes(1);
  });

  it('offers retry after a network timeout and retries the same slug successfully', async () => {
    const content = {
      id: 'page-1',
      title: 'Recovered content page',
      slug: 'missing-slug',
      kind: 1,
      body: '<p>Loaded after retry</p>',
      summary: 'Recovered summary',
      status: 2,
      updatedAt: '2026-12-08T00:00:00Z',
      placement: 0,
      isFeatured: false,
      sortOrder: 0
    };
    const fetchMock = vi.fn()
      .mockRejectedValueOnce(new TypeError('network timeout'))
      .mockResolvedValueOnce(new Response(JSON.stringify(content), {
        status: 200,
        headers: { 'Content-Type': 'application/json' }
      }));
    vi.stubGlobal('fetch', fetchMock);
    renderContentPage();

    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toContain('network timeout');
    const retry = screen.getByRole('button', { name: 'تلاش دوباره' });
    fireEvent.click(retry);

    expect(await screen.findByRole('heading', { name: 'Recovered content page' })).toBeTruthy();
    expect(screen.getByText('Loaded after retry')).toBeTruthy();
    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2));
    const requestedUrls = fetchMock.mock.calls.map(([url]) => String(url));
    expect(requestedUrls[0]).toContain('/pages/missing-slug');
    expect(requestedUrls[1]).toContain('/pages/missing-slug');
    expect(screen.queryByRole('button', { name: 'تلاش دوباره' })).toBeNull();
  });

  it('keeps page B visible when the previous slug A request resolves late', async () => {
    let resolveA!: (response: Response) => void;
    let resolveB!: (response: Response) => void;
    const requestA = new Promise<Response>((resolve) => { resolveA = resolve; });
    const requestB = new Promise<Response>((resolve) => { resolveB = resolve; });
    const fetchMock = vi.fn((input: RequestInfo | URL, _init?: RequestInit): Promise<Response> => {
      const url = String(input);
      if (url.includes('/pages/slug-a')) return requestA;
      if (url.includes('/pages/slug-b')) return requestB;
      throw new Error(`Unexpected content request: ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    const router = createMemoryRouter([
      { path: '/pages/:slug', element: <><CurrentPath /><ContentPage /></> }
    ], { initialEntries: ['/pages/slug-a'] });
    render(<RouterProvider router={router} />);

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(1));
    expect(String(fetchMock.mock.calls[0]?.[0])).toContain('/pages/slug-a');
    const signalA = (fetchMock.mock.calls[0]?.[1] as RequestInit | undefined)?.signal;

    await router.navigate('/pages/slug-b');
    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2));
    expect(String(fetchMock.mock.calls[1]?.[0])).toContain('/pages/slug-b');
    expect(signalA?.aborted).toBe(true);

    const responseFor = (slug: string, title: string) => new Response(JSON.stringify({
      id: `page-${slug}`,
      title,
      slug,
      kind: 1,
      body: `<p>${title} body</p>`,
      summary: `${title} summary`,
      status: 2,
      updatedAt: '2026-12-08T00:00:00Z',
      placement: 0,
      isFeatured: false,
      sortOrder: 0
    }), { status: 200, headers: { 'Content-Type': 'application/json' } });

    await act(async () => {
      resolveB(responseFor('slug-b', 'Page B unique title'));
    });
    expect(await screen.findByRole('heading', { name: 'Page B unique title' })).toBeTruthy();

    await act(async () => {
      resolveA(responseFor('slug-a', 'Page A late title'));
    });

    expect(screen.getByTestId('current-path').textContent).toBe('/pages/slug-b');
    expect(screen.getByRole('heading', { name: 'Page B unique title' })).toBeTruthy();
    expect(screen.queryByRole('heading', { name: 'Page A late title' })).toBeNull();
  });
});

describe('ContentPage published heading', () => {
  afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
  });

  it('renders exactly one level-one heading with the published page title', async () => {
    const fixture = {
      id: 'page-heading',
      title: 'Published pantry guide',
      slug: 'pantry-guide',
      kind: 1,
      body: '<p>Page content</p>',
      summary: 'A useful guide',
      status: 2,
      updatedAt: '2026-12-08T00:00:00Z',
      placement: 0,
      isFeatured: false,
      sortOrder: 0
    };
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(JSON.stringify(fixture), {
      status: 200,
      headers: { 'Content-Type': 'application/json' }
    })));
    renderContentPage();

    const levelOneHeadings = await screen.findAllByRole('heading', { level: 1 });
    expect(levelOneHeadings).toHaveLength(1);
    const pageTitle = screen.getByRole('heading', { level: 1, name: fixture.title });
    expect(pageTitle.hidden).toBe(false);
    expect(getComputedStyle(pageTitle).display).not.toBe('none');
    expect(getComputedStyle(pageTitle).visibility).not.toBe('hidden');
    expect(levelOneHeadings[0]?.textContent).toBe(fixture.title);
  });
});
