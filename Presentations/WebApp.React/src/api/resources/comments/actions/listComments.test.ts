import { afterEach, describe, expect, it, vi } from 'vitest';

const get = vi.hoisted(() => vi.fn());
vi.mock('../../../client', () => ({ get }));

import { listComments } from './listComments';

describe('listComments', () => {
  afterEach(() => get.mockReset());

  it('requests bounded pages while preserving the array response contract', async () => {
    get.mockResolvedValue([]);
    const signal = new AbortController().signal;

    await listComments('product / 1', signal, 20, 20);

    expect(get).toHaveBeenCalledWith('api/products/product%20%2F%201/comments?skip=20&take=20', { signal });
    expect(await listComments('product-1', signal, -5, 500)).toEqual([]);
    expect(get).toHaveBeenLastCalledWith('api/products/product-1/comments?skip=0&take=50', { signal });
  });
});
