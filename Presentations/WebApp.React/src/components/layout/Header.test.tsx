import { act } from 'react';
import { createRoot, type Root } from 'react-dom/client';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { Header } from './Header';

vi.mock('../../auth/AuthProvider', () => ({ useAuth: () => ({ isAuthenticated: false, user: null }) }));
vi.mock('../../state/CartProvider', () => ({ useCart: () => ({ itemCount: 3 }) }));
vi.mock('../../state/WishlistProvider', () => ({ useWishlist: () => ({ ids: new Set(['one', 'two']) }) }));
vi.mock('../../state/SiteProvider', () => ({ useSite: () => ({ settings: null }) }));
vi.mock('../../state/ThemeProvider', () => ({ useTheme: () => ({ theme: 'light', toggle: vi.fn() }) }));
vi.mock('../search/SearchOverlay', () => ({ useSearchOverlay: () => ({ open: vi.fn() }) }));
vi.mock('../shop/MiniCartSheet', () => ({ MiniCartSheet: () => null }));
vi.mock('./SideNavigation', () => ({ SideNavigation: () => null }));

let host: HTMLDivElement | null = null;
let root: Root | null = null;

afterEach(() => {
  if (root) act(() => root?.unmount());
  host?.remove();
  root = null;
  host = null;
});

describe('mobile storefront header actions', () => {
  it('exposes search, saved items, and cart with accessible counts', () => {
    host = document.createElement('div');
    document.body.append(host);
    root = createRoot(host);

    act(() => root?.render(<MemoryRouter><Header /></MemoryRouter>));

    expect(host.querySelector('button[aria-label="جست‌وجو در فروشگاه"]')).not.toBeNull();
    expect(host.querySelector('a[href="/wishlist"]')?.getAttribute('aria-label')).toContain('2 کالا');
    expect(host.querySelector('a[href="/cart"]')?.getAttribute('aria-label')).toContain('3 کالا');
  });
});
