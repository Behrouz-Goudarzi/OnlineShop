import { NavLink } from 'react-router-dom';
import { APP_NAME } from '../../api/config';
import { useAuth } from '../../auth/AuthProvider';
import { SearchSuggest } from '../search/SearchSuggest';
import { useCart } from '../../state/CartProvider';
import { useCompare } from '../../state/CompareProvider';
import { useTheme } from '../../state/ThemeProvider';

const links = [
  { to: '/', label: 'خانه', end: true },
  { to: '/categories', label: 'دسته‌بندی‌ها' },
  { to: '/search', label: 'فروشگاه' },
  { to: '/offers', label: 'پیشنهادها' },
  { to: '/wishlist', label: 'ذخیره‌شده‌ها' },
  { to: '/compare', label: 'مقایسه' }
];

export function Header() {
  const { isAuthenticated, user } = useAuth();
  const { itemCount } = useCart();
  const { ids: compareIds } = useCompare();
  const { theme, toggle } = useTheme();

  return (
    <header className="site-header">
      <div className="header-inner">
        <NavLink to="/" className="brand" aria-label={APP_NAME}>
          <span className="brand-mark" aria-hidden="true">🌾</span>
          <span>{APP_NAME}</span>
        </NavLink>

        <div className="header-search-slot">
          <SearchSuggest />
        </div>

        <nav className="desktop-navigation" aria-label="ناوبری اصلی">
          {links.map((link) => (
            <NavLink key={link.to} to={link.to} end={link.end} className={({ isActive }) => (isActive ? 'active' : undefined)}>
              {link.label}
              {link.to === '/compare' && compareIds.length > 0 ? <span className="nav-badge">{compareIds.length}</span> : null}
            </NavLink>
          ))}
        </nav>

        <div className="header-actions">
          <NavLink to={isAuthenticated ? '/account' : '/login'} className="account-link">
            <span aria-hidden="true">👤</span>
            <span>{isAuthenticated ? user?.displayName || 'حساب من' : 'ورود'}</span>
          </NavLink>
          <button type="button" className="icon-button" onClick={toggle} aria-label={theme === 'dark' ? 'حالت روشن' : 'حالت تیره'}>
            {theme === 'dark' ? '☀️' : '🌙'}
          </button>
          <NavLink to="/cart" className="cart-link" aria-label={`سبد خرید، ${itemCount} کالا`}>
            <span aria-hidden="true">🛒</span>
            {itemCount > 0 ? <span className="nav-badge">{itemCount}</span> : null}
          </NavLink>
        </div>
      </div>
    </header>
  );
}
