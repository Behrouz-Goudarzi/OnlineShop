import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { SearchSuggest } from './SearchSuggest';

function CurrentPath() {
  const location = useLocation();
  return <output data-testid="current-path">{location.pathname}{location.search}</output>;
}

describe('SearchSuggest request cadence', () => {
  afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
    vi.useRealTimers();
  });

  it('records product suggestion requests while typing at a fixed interval', async () => {
    vi.useFakeTimers();
    let productSuggestionFetches = 0;
    const fetchMock = vi.fn((input: RequestInfo | URL): Promise<Response> => {
      const url = new URL(String(input));
      if (url.pathname.endsWith('/api/catalog/categories')) {
        return Promise.resolve(new Response('[]', { status: 200 }));
      }
      if (url.pathname.endsWith('/api/catalog/products')) {
        productSuggestionFetches += 1;
        return Promise.resolve(new Response(JSON.stringify({ items: [], totalCount: 0 }), {
          status: 200,
          headers: { 'Content-Type': 'application/json' }
        }));
      }
      throw new Error(`Unexpected request: ${url.pathname}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    render(<MemoryRouter><SearchSuggest /></MemoryRouter>);
    const input = screen.getByRole('combobox');
    fireEvent.focus(input);

    const countBeforeFirstCharacter = productSuggestionFetches;
    const query = 'rice';
    for (const [index] of Array.from(query).entries()) {
      fireEvent.change(input, { target: { value: query.slice(0, index + 1) } });
      if (index < query.length - 1) {
        await act(async () => { await vi.advanceTimersByTimeAsync(100); });
      }
    }
    const countAfterLastCharacter = productSuggestionFetches;

    await act(async () => { await vi.advanceTimersByTimeAsync(220); });
    const countAfterDebounce = productSuggestionFetches;

    expect(countBeforeFirstCharacter).toBe(0);
    expect(countAfterLastCharacter).toBe(0);
    expect(countAfterDebounce).toBe(1);
  });

  it('keeps final-query suggestions when the previous query resolves late', async () => {
    vi.useFakeTimers();
    let resolveShort!: (response: Response) => void;
    let resolveFinal!: (response: Response) => void;
    const shortResponse = new Promise<Response>((resolve) => { resolveShort = resolve; });
    const finalResponse = new Promise<Response>((resolve) => { resolveFinal = resolve; });
    let productRequestCount = 0;
    const productSearchTerms: string[] = [];
    const fetchMock = vi.fn((input: RequestInfo | URL): Promise<Response> => {
      const url = new URL(String(input));
      if (url.pathname.endsWith('/api/catalog/categories')) {
        return Promise.resolve(new Response('[]', { status: 200 }));
      }
      if (url.pathname.endsWith('/api/catalog/products')) {
        productRequestCount += 1;
        productSearchTerms.push(url.searchParams.get('search') ?? '');
        return productRequestCount === 1 ? shortResponse : finalResponse;
      }
      throw new Error(`Unexpected request: ${url.pathname}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    render(<MemoryRouter><SearchSuggest /></MemoryRouter>);
    const input = screen.getByRole('combobox');
    fireEvent.focus(input);
    fireEvent.change(input, { target: { value: 'ri' } });
    await act(async () => { await vi.advanceTimersByTimeAsync(220); });
    expect(productRequestCount).toBe(1);
    expect(productSearchTerms[0]).toBe('ri');

    fireEvent.change(input, { target: { value: 'rice' } });
    await act(async () => { await vi.advanceTimersByTimeAsync(220); });
    expect(productRequestCount).toBe(2);
    expect(productSearchTerms[1]).toBe('rice');

    const productResponse = (id: string, name: string) => new Response(JSON.stringify({
      items: [{ id, name, available: true, unit: 'kg' }],
      totalCount: 1
    }), { status: 200, headers: { 'Content-Type': 'application/json' } });

    await act(async () => {
      resolveFinal(productResponse('final', 'Final query product'));
      await Promise.resolve();
      await Promise.resolve();
      await Promise.resolve();
    });
    expect(screen.getByRole('option', { name: /Final query product/ })).toBeTruthy();

    await act(async () => {
      resolveShort(productResponse('short', 'Short query product'));
      await Promise.resolve();
      await Promise.resolve();
      await Promise.resolve();
    });

    expect(screen.getByRole('option', { name: /Final query product/ })).toBeTruthy();
    expect(screen.queryByRole('option', { name: /Short query product/ })).toBeNull();
  });

  it('navigates to the keyboard-active suggestion instead of the first option', async () => {
    vi.useFakeTimers();
    const fetchMock = vi.fn((input: RequestInfo | URL): Promise<Response> => {
      const url = new URL(String(input));
      if (url.pathname.endsWith('/api/catalog/categories')) {
        return Promise.resolve(new Response('[]', { status: 200 }));
      }
      if (url.pathname.endsWith('/api/catalog/products')) {
        return Promise.resolve(new Response(JSON.stringify({
          items: [
            { id: 'sku-first', slug: 'rice-first', name: 'First rice product', available: true, unit: 'kg' },
            { id: 'sku-second', slug: 'rice-second', name: 'Second rice product', available: true, unit: 'kg' }
          ],
          totalCount: 2
        }), { status: 200, headers: { 'Content-Type': 'application/json' } }));
      }
      throw new Error(`Unexpected request: ${url.pathname}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    render(
      <MemoryRouter initialEntries={['/']}>
        <SearchSuggest />
        <CurrentPath />
      </MemoryRouter>
    );
    const input = screen.getByRole('combobox');
    fireEvent.focus(input);
    fireEvent.change(input, { target: { value: 'rice' } });
    await act(async () => {
      await vi.advanceTimersByTimeAsync(220);
      await Promise.resolve();
      await Promise.resolve();
      await Promise.resolve();
    });

    const firstOption = screen.getByRole('option', { name: /First rice product/ });
    const secondOption = screen.getByRole('option', { name: /Second rice product/ });
    fireEvent.keyDown(input, { key: 'ArrowDown' });
    fireEvent.keyDown(input, { key: 'ArrowDown' });
    expect(secondOption.getAttribute('aria-selected')).toBe('true');
    expect(firstOption.getAttribute('aria-selected')).toBe('false');

    fireEvent.keyDown(input, { key: 'Enter' });

    expect(screen.getByTestId('current-path').textContent).toBe('/products/rice-second');
  });

  it('does not submit a search while an IME composition is active', async () => {
    vi.useFakeTimers();
    const fetchMock = vi.fn((input: RequestInfo | URL): Promise<Response> => {
      const url = new URL(String(input));
      if (url.pathname.endsWith('/api/catalog/categories')) {
        return Promise.resolve(new Response('[]', { status: 200 }));
      }
      if (url.pathname.endsWith('/api/catalog/products')) {
        return Promise.resolve(new Response(JSON.stringify({ items: [], totalCount: 0 }), {
          status: 200,
          headers: { 'Content-Type': 'application/json' }
        }));
      }
      throw new Error(`Unexpected request: ${url.pathname}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    render(
      <MemoryRouter initialEntries={['/']}>
        <SearchSuggest />
        <CurrentPath />
      </MemoryRouter>
    );
    const input = screen.getByRole('combobox');
    fireEvent.focus(input);
    fireEvent.change(input, { target: { value: 'rice' } });
    await act(async () => {
      await vi.advanceTimersByTimeAsync(220);
      await Promise.resolve();
      await Promise.resolve();
      await Promise.resolve();
    });
    expect(input.getAttribute('aria-expanded')).toBe('true');
    expect(screen.getAllByRole('option').every((option) => option.getAttribute('aria-selected') === 'false')).toBe(true);

    const form = input.closest('form');
    if (!form) throw new Error('SearchSuggest form not found');
    const submitSpy = vi.fn();
    form.addEventListener('submit', submitSpy);
    const pressEnter = (isComposing: boolean) => {
      const notCanceled = fireEvent.keyDown(input, { key: 'Enter', isComposing });
      // jsdom does not perform a browser's implicit Enter submission; model that default only when keydown permits it.
      if (notCanceled) fireEvent.submit(form);
    };

    fireEvent.compositionStart(input);
    pressEnter(true);
    expect(submitSpy).not.toHaveBeenCalled();
    expect(screen.getByTestId('current-path').textContent).toBe('/');

    fireEvent.compositionEnd(input);
    pressEnter(false);
    expect(submitSpy).toHaveBeenCalledTimes(1);
    expect(screen.getByTestId('current-path').textContent).toBe('/search?q=rice');
  });
});
