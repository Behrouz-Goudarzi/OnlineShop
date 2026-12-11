import { useEffect } from 'react';
import { Outlet, useLocation } from 'react-router-dom';
import { PwaLayer } from '../pwa/PwaLayer';
import { SiteGraph } from '../seo/SiteGraph';
import { useCart } from '../../state/CartProvider';
import { useSite } from '../../state/SiteProvider';
import { useWishlist } from '../../state/WishlistProvider';
import { BottomNav } from './BottomNav';
import { CompareBar } from '../ui/CompareBar';
import { Footer } from './Footer';
import { Header } from './Header';
import { SupportLauncher } from './SupportLauncher';

export function Shell() {
  const { settings } = useSite();
  const { error: cartError } = useCart();
  const { error: wishlistError } = useWishlist();
  const location = useLocation();

  // A new route starts at the top, like a normal page navigation.
  useEffect(() => {
    window.scrollTo({ top: 0, behavior: 'instant' as ScrollBehavior });
  }, [location.pathname]);

  return (
    <div className="storefront">
      <SiteGraph />
      <a className="skip-link" href="#main-content">رفتن به محتوا</a>
      <Header />
      <PwaLayer />
      <div className="shell page-body">
        {cartError ? <p className="inline-error" role="alert">{cartError}</p> : null}
        {wishlistError ? <p className="inline-error" role="alert">{wishlistError}</p> : null}
        <main id="main-content" tabIndex={-1}>
          <Outlet context={settings} />
        </main>
      </div>
      <Footer settings={settings} />
      <BottomNav />
      <CompareBar />
      {location.pathname !== '/support' && <SupportLauncher />}
    </div>
  );
}
