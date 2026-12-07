import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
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
});
