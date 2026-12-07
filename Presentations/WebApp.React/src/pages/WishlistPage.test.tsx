import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { useWishlist } from '../state/WishlistProvider';
import { WishlistPage } from './WishlistPage';

vi.mock('../state/WishlistProvider', () => ({ useWishlist: vi.fn() }));

const useWishlistMock = vi.mocked(useWishlist);

function renderWishlist() {
  return render(
    <MemoryRouter>
      <WishlistPage />
    </MemoryRouter>
  );
}

describe('Storefront WishlistPage', () => {
  beforeEach(() => {
    useWishlistMock.mockReturnValue({
      ids: new Set<string>(),
      products: [],
      loading: false,
      error: null,
      reload: vi.fn()
    } as ReturnType<typeof useWishlist>);
  });

  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('shows the empty wishlist message when no products are saved', () => {
    renderWishlist();

    expect(screen.getByText('لیست ذخیره‌شده‌ها خالی است.')).toBeTruthy();
    expect(screen.getByText('روی قلب کنار هر محصول بزنید تا اینجا ذخیره شود.')).toBeTruthy();
  });
});
