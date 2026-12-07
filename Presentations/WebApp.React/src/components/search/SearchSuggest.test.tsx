import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { SearchSuggest } from './SearchSuggest';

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
});
