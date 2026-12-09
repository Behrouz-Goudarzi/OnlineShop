import { beforeEach, describe, expect, it, vi } from 'vitest';

const get = vi.hoisted(() => vi.fn());
vi.mock('../../../client', () => ({ get }));

import { resolveProductSlug } from './resolveProductSlug';

describe('resolveProductSlug', () => {
  beforeEach(() => get.mockReset());

  it('requests the encoded public slug and forwards cancellation', async () => {
    const signal = new AbortController().signal;
    get.mockResolvedValue({ status: 'ok', product: { productId: 'product-1', name: 'چای سبز', slug: 'چای-سبز' } });

    await resolveProductSlug('چای سبز', signal);

    expect(get).toHaveBeenCalledWith('api/catalog/products/by-slug/%DA%86%D8%A7%DB%8C%20%D8%B3%D8%A8%D8%B2', { signal });
  });
});
