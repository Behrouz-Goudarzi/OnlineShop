import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { useLocation, MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { SideNavigation } from './SideNavigation';

const recentScreens = vi.hoisted(() => [
  { path: '/products/one', title: 'محصول یک', description: 'توضیح محصول یک', icon: 'Basket' },
  { path: '/products/two', title: 'محصول دو', description: 'توضیح محصول دو', icon: 'Basket' }
]);

vi.mock('../../api/resources/catalog/actions/listCategories', () => ({ listCategories: vi.fn() }));
vi.mock('../../hooks/useAsync', () => ({ useAsync: () => ({ data: [] }) }));
vi.mock('../../state/RecentScreensProvider', () => ({
  useRecentScreens: () => ({ recent: recentScreens, clear: vi.fn() })
}));
vi.mock('../../state/SiteProvider', () => ({ useSite: () => ({ settings: null }) }));
vi.mock('../../state/CartProvider', () => ({ useCart: () => ({ itemCount: 0 }) }));
vi.mock('../../state/ThemeProvider', () => ({ useTheme: () => ({ theme: 'light', toggle: vi.fn() }) }));
vi.mock('../search/SearchOverlay', () => ({ useSearchOverlay: () => ({ open: vi.fn() }) }));

function Location() {
  const location = useLocation();
  return <output data-testid="location">{location.pathname}</output>;
}

describe('SideNavigation recent deck', () => {
  afterEach(cleanup);

  it('keeps an install action in the more menu and shows manual browser instructions', () => {
    render(
      <MemoryRouter initialEntries={['/']}>
        <SideNavigation open onClose={vi.fn()} />
        <Location />
      </MemoryRouter>
    );

    fireEvent.click(screen.getByRole('button', { name: 'نصب فروشگاه روی گوشی' }));

    expect(screen.getByText(/منوی بیشترِ مرورگر/)).toBeTruthy();
  });

  it('brings a lower card to the front on tap and navigates only when the top card is tapped', () => {
    render(
      <MemoryRouter initialEntries={['/']}>
        <SideNavigation open onClose={vi.fn()} />
        <Location />
      </MemoryRouter>
    );

    const lower = screen.getByRole('button', { name: /محصول دو/ });
    fireEvent.click(lower);
    expect(screen.getByTestId('location').textContent).toBe('/');
    expect(screen.getByRole('button', { name: /محصول دو/ }).style.getPropertyValue('--depth')).toBe('0');

    fireEvent.click(screen.getByRole('button', { name: /محصول دو/ }));
    expect(screen.getByTestId('location').textContent).toBe('/products/two');
  });

  it('rotates the deck when the top card is dragged down beyond the threshold', () => {
    render(
      <MemoryRouter initialEntries={['/']}>
        <SideNavigation open onClose={vi.fn()} />
        <Location />
      </MemoryRouter>
    );
    const top = screen.getByRole('button', { name: /محصول یک/ });

    fireEvent.pointerDown(top, { pointerId: 1, clientY: 10 });
    fireEvent.pointerMove(top, { pointerId: 1, clientY: 110 });
    expect(top.style.getPropertyValue('--drag-y')).toBe('100px');
    fireEvent.pointerUp(top, { pointerId: 1, clientY: 110 });

    expect(screen.getByTestId('location').textContent).toBe('/');
    expect(screen.getByRole('button', { name: /محصول دو/ }).style.getPropertyValue('--depth')).toBe('0');
  });
});
