import { useEffect, useState } from 'react';
import { Outlet, useLocation } from 'react-router-dom';
import { getSiteSettings } from '../../api/resources/site/actions/getSiteSettings';
import type { PublicSiteSettings } from '../../api/types';
import { useCart } from '../../state/CartProvider';
import { useWishlist } from '../../state/WishlistProvider';
import { BottomNav } from './BottomNav';
import { Footer } from './Footer';
import { Header } from './Header';

export function Shell() {
  const [settings, setSettings] = useState<PublicSiteSettings | null>(null);
  const { error: cartError } = useCart();
  const { error: wishlistError } = useWishlist();
  const location = useLocation();

  useEffect(() => {
    const controller = new AbortController();
    getSiteSettings(controller.signal)
      .then(setSettings)
      .catch(() => setSettings(null));
    return () => controller.abort();
  }, []);

  // A new route starts at the top, like a normal page navigation.
  useEffect(() => {
    window.scrollTo({ top: 0, behavior: 'instant' as ScrollBehavior });
  }, [location.pathname]);

  return (
    <div className="storefront">
      <a className="skip-link" href="#main-content">رفتن به محتوا</a>
      <Header />
      <div className="shell page-body">
        {cartError ? <p className="inline-error" role="alert">{cartError}</p> : null}
        {wishlistError ? <p className="inline-error" role="alert">{wishlistError}</p> : null}
        <main id="main-content" tabIndex={-1}>
          <Outlet context={settings} />
        </main>
      </div>
      <Footer settings={settings} />
      <BottomNav />
    </div>
  );
}
