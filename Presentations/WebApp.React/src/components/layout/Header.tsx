import { useState } from 'react';
import { createPortal } from 'react-dom';
import { NavLink } from 'react-router-dom';
import { APP_NAME } from '../../api/config';
import { useAuth } from '../../auth/AuthProvider';
import { useSearchOverlay } from '../search/SearchOverlay';
import { useCart } from '../../state/CartProvider';
import { useSite } from '../../state/SiteProvider';
import { useTheme } from '../../state/ThemeProvider';
import { SideNavigation } from './SideNavigation';

/**
 * The header keeps only the tools a shopper needs on every screen: menu, brand,
 * search, theme and the cart. The destinations moved to the side drawer.
 */
export function Header() {
  const { isAuthenticated, user } = useAuth();
  const { itemCount } = useCart();
  const { theme, toggle } = useTheme();
  const { settings } = useSite();
  const search = useSearchOverlay();
  const [menuOpen, setMenuOpen] = useState(false);

  return (
    <>
      <header className="site-header">
        <div className="header-inner">
          <button
            type="button"
            className="icon-button header-menu-button"
            onClick={() => setMenuOpen(true)}
            aria-label="باز کردن منوی اصلی"
            aria-haspopup="dialog"
          >
            <span aria-hidden="true">☰</span>
          </button>

          <NavLink to="/" className="brand" aria-label={settings?.siteName || APP_NAME}>
            {settings?.logoUrl ? (
              <img className="brand-logo" src={settings.logoUrl} alt="" width={32} height={32} decoding="async" />
            ) : (
              <span className="brand-mark" aria-hidden="true">🌾</span>
            )}
            <span className="brand-name">{settings?.siteName || APP_NAME}</span>
          </NavLink>

          <div className="header-actions">
            <button
              type="button"
              className="icon-button header-theme-button"
              onClick={toggle}
              aria-label={theme === 'dark' ? 'حالت روشن' : 'حالت تیره'}
            >
              <span aria-hidden="true">{theme === 'dark' ? '☀️' : '🌙'}</span>
            </button>
            <button
              type="button"
              className="icon-button header-search-button"
              onClick={() => search.open('header')}
              aria-label="جست‌وجو در فروشگاه"
            >
              <span aria-hidden="true">🔍</span>
            </button>
            <NavLink to="/cart" className="cart-link" aria-label={`سبد خرید، ${itemCount} کالا`}>
              <span aria-hidden="true">🛒</span>
              {itemCount > 0 ? <span className="nav-badge">{itemCount}</span> : null}
            </NavLink>
            <NavLink to={isAuthenticated ? '/account' : '/login'} className="account-link">
              <span aria-hidden="true">👤</span>
              <span className="account-label">{isAuthenticated ? user?.displayName || 'حساب من' : 'ورود'}</span>
            </NavLink>
          </div>
        </div>
      </header>
      {menuOpen ? createPortal(<SideNavigation open onClose={() => setMenuOpen(false)} />, document.body) : null}
    </>
  );
}
