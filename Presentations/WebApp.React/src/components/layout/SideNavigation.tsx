import { useEffect, useRef, useState, type CSSProperties, type PointerEvent as ReactPointerEvent } from 'react';
import { NavLink, useNavigate } from 'react-router-dom';
import { APP_NAME } from '../../api/config';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { categoryPath } from '../../lib/publicPaths';
import { useAsync } from '../../hooks/useAsync';
import { Icon } from '../../icons/Icon';
import { accountLinks, mainLinks } from '../../navigation/links';
import { useCart } from '../../state/CartProvider';
import { useRecentScreens } from '../../state/RecentScreensProvider';
import { useSite } from '../../state/SiteProvider';
import { useTheme } from '../../state/ThemeProvider';
import { mediaUrl } from '../../lib/site';
import { useSearchOverlay } from '../search/SearchOverlay';
import { getInstallAvailability, requestAppInstall, subscribeInstallAvailability, type InstallAvailability } from '../../pwa/installPrompt';

/**
 * skill: side-navigation
 * The drawer opens on the right. It is a working surface, not a link list: a search
 * field, the cart and order tiles, the categories the shopper actually browses, and a
 * deck of the last screens that can be dragged or wheeled to reach older ones.
 */
export function SideNavigation({ open, onClose }: { open: boolean; onClose: () => void }) {
  const panelRef = useRef<HTMLDivElement | null>(null);
  const navigate = useNavigate();
  const { recent, clear } = useRecentScreens();
  const { settings } = useSite();
  const { theme, toggle } = useTheme();
  const { itemCount } = useCart();
  const search = useSearchOverlay();
  const categories = useAsync((signal) => listCategories(signal), []);

  const [deck, setDeck] = useState(recent);
  const startY = useRef<number | null>(null);
  const dragYRef = useRef(0);
  const drawerCloseStartX = useRef<number | null>(null);
  const drawerDragRef = useRef(0);
  const rotated = useRef(false);
  const wheelLock = useRef(false);
  const [dragY, setDragY] = useState(0);
  const [deckDragging, setDeckDragging] = useState(false);
  const [drawerDragX, setDrawerDragX] = useState(0);
  const [drawerDragging, setDrawerDragging] = useState(false);
  const [installAvailability, setInstallAvailability] = useState<InstallAvailability>(() => getInstallAvailability());
  const [showInstallHelp, setShowInstallHelp] = useState(false);

  useEffect(() => setDeck(recent), [recent]);

  useEffect(() => subscribeInstallAvailability(() => setInstallAvailability(getInstallAvailability())), []);

  useEffect(() => {
    if (!open) return;
    const panel = panelRef.current;
    const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    panel?.querySelector<HTMLElement>('a, button')?.focus();
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    function onKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        onClose();
        return;
      }
      if (event.key !== 'Tab' || !panel) return;
      const focusable = Array.from(panel.querySelectorAll<HTMLElement>('a, button'));
      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (!first || !last) return;
      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    }

    document.addEventListener('keydown', onKeyDown);
    return () => {
      document.removeEventListener('keydown', onKeyDown);
      document.body.style.overflow = previousOverflow;
      previous?.focus();
    };
  }, [open, onClose]);

  if (!open) return null;

  function go(path: string) {
    onClose();
    navigate(path);
  }

  function rotate(direction: 1 | -1) {
    setDeck((current) => {
      if (current.length < 2) return current;
      if (direction === 1) {
        const [first, ...rest] = current;
        return first ? [...rest, first] : current;
      }
      const last = current[current.length - 1];
      return last ? [last, ...current.slice(0, -1)] : current;
    });
  }

  function onDeckDown(event: ReactPointerEvent<HTMLDivElement>) {
    if (!(event.target instanceof Element) || !event.target.closest('.side-nav-card')) return;
    startY.current = event.clientY;
    dragYRef.current = 0;
    setDragY(0);
    setDeckDragging(true);
    rotated.current = false;
  }

  function onDeckMove(event: ReactPointerEvent<HTMLDivElement>) {
    if (startY.current === null) return;
    const delta = Math.max(0, event.clientY - startY.current);
    dragYRef.current = Math.min(delta, 112);
    setDragY(dragYRef.current);
  }

  function onDeckUp() {
    if (startY.current === null) return;
    startY.current = null;
    setDeckDragging(false);
    setDragY(0);
    if (dragYRef.current >= 72) {
      rotate(1);
      rotated.current = true;
    }
    dragYRef.current = 0;
  }

  function bringToTop(path: string) {
    setDeck((current) => {
      const index = current.findIndex((entry) => entry.path === path);
      if (index <= 0) return current;
      const selected = current[index];
      return selected ? [selected, ...current.slice(0, index), ...current.slice(index + 1)] : current;
    });
  }

  function onDrawerPointerDown(event: ReactPointerEvent<HTMLDivElement>) {
    const bounds = event.currentTarget.getBoundingClientRect();
    drawerCloseStartX.current = event.clientX >= bounds.right - 24 ? event.clientX : null;
    drawerDragRef.current = 0;
    setDrawerDragX(0);
    setDrawerDragging(drawerCloseStartX.current !== null);
    if (drawerCloseStartX.current !== null && typeof event.currentTarget.setPointerCapture === 'function') event.currentTarget.setPointerCapture(event.pointerId);
  }

  function onDrawerPointerMove(event: ReactPointerEvent<HTMLDivElement>) {
    const start = drawerCloseStartX.current;
    if (start === null) return;
    drawerDragRef.current = Math.max(0, Math.min(260, event.clientX - start));
    setDrawerDragX(drawerDragRef.current);
  }

  function onDrawerPointerUp(event: ReactPointerEvent<HTMLDivElement>) {
    const start = drawerCloseStartX.current;
    drawerCloseStartX.current = null;
    const distance = start === null ? 0 : Math.max(drawerDragRef.current, event.clientX - start);
    drawerDragRef.current = 0;
    setDrawerDragging(false);
    if (distance >= 64) {
      setDrawerDragX(260);
      window.setTimeout(onClose, 220);
    } else setDrawerDragX(0);
  }

  const top = deck[0];

  return (
    <div className="side-nav-backdrop" onClick={onClose}>
      <div
        className={`side-nav${drawerDragging ? ' is-dragging' : ''}`}
        style={{ '--drawer-drag-x': `${drawerDragX}px` } as CSSProperties}
        role="dialog"
        aria-modal="true"
        aria-labelledby="side-nav-title"
        ref={panelRef}
        onClick={(event) => event.stopPropagation()}
        onPointerDown={onDrawerPointerDown}
        onPointerMove={onDrawerPointerMove}
        onPointerUp={onDrawerPointerUp}
      >
        <header className="side-nav-head">
          <span className="brand">
            {settings?.logoUrl ? (
              <img className="brand-logo" src={mediaUrl(settings.logoUrl)} alt="" width={32} height={32} />
            ) : (
              <span className="brand-mark" aria-hidden="true"><Icon name="Wheat" /></span>
            )}
            <span id="side-nav-title">{settings?.siteName || APP_NAME}</span>
          </span>
          <button type="button" className="icon-button" onClick={onClose} aria-label="بستن منو">
            <Icon name="Close" />
          </button>
        </header>

        <button
          type="button"
          className="side-nav-search"
          onClick={() => {
            onClose();
            search.open('header');
          }}
        >
          <Icon name="Search" size={20} />
          <span>جست‌وجوی محصول، مثلاً عدس یا زعفران…</span>
        </button>

        <div className="side-nav-tiles">
          <NavLink to="/cart" className="side-nav-tile" onClick={onClose}>
            <span className="side-nav-tile-icon" aria-hidden="true"><Icon name="Cart" /></span>
            <strong>{itemCount > 0 ? `${itemCount} کالا` : 'خالی'}</strong>
            <small>سبد خرید</small>
          </NavLink>
          <NavLink to="/orders" className="side-nav-tile" onClick={onClose}>
            <span className="side-nav-tile-icon" aria-hidden="true"><Icon name="Box" /></span>
            <strong>پیگیری</strong>
            <small>سفارش‌ها</small>
          </NavLink>
          <NavLink to="/wishlist" className="side-nav-tile" onClick={onClose}>
            <span className="side-nav-tile-icon" aria-hidden="true"><Icon name="Heart" /></span>
            <strong>نگه‌داشته</strong>
            <small>ذخیره‌شده‌ها</small>
          </NavLink>
        </div>

        {deck.length > 0 ? (
          <section className="side-nav-recent" aria-labelledby="side-nav-recent-title">
            <div className="side-nav-recent-head">
              <h2 id="side-nav-recent-title">صفحه‌های اخیر</h2>
              <button type="button" className="side-nav-clear-history" onClick={clear} aria-label="پاک کردن تاریخچهٔ صفحه‌ها"><Icon name="Close" size={16} /></button>
            </div>
            <div
              className={`side-nav-stack${deckDragging ? ' is-dragging' : ''}`}
              onPointerDown={onDeckDown}
              onPointerMove={onDeckMove}
              onPointerUp={onDeckUp}
              onPointerCancel={onDeckUp}
              onWheel={(event) => {
                // A trackpad swipe moves the deck; a plain vertical wheel still scrolls the drawer.
                if (Math.abs(event.deltaX) < 10 || wheelLock.current) return;
                wheelLock.current = true;
                rotate(event.deltaX > 0 ? 1 : -1);
                window.setTimeout(() => {
                  wheelLock.current = false;
                }, 240);
              }}
            >
              {deck.slice(0, 3).map((screen, index) => (
                <button
                  key={screen.path}
                  type="button"
                  className="side-nav-card"
                  style={{ '--depth': index, '--drag-y': index === 0 ? `${dragY}px` : '0px' } as CSSProperties}
                  onClick={() => {
                    if (rotated.current) {
                      rotated.current = false;
                      return;
                    }
                    if (index === 0) go(screen.path);
                    else bringToTop(screen.path);
                  }}
                >
                  <span className="side-nav-card-icon" aria-hidden="true"><Icon name={screen.icon} size={20} /></span>
                  <span className="side-nav-card-body">
                    <strong>{screen.title}</strong>
                    <small>{screen.description ?? screen.path}</small>
                  </span>
                </button>
              ))}
            </div>
            <p className="side-nav-hint">
              {top ? `روی «${top.title}» هستید؛ کارت زیرین را انتخاب کنید تا جلو بیاید، یا کارت جلو را باز کنید.` : null}
            </p>
          </section>
        ) : null}

        {(categories.data ?? []).length > 0 ? (
          <section className="side-nav-categories" aria-labelledby="side-nav-categories-title">
            <h2 id="side-nav-categories-title">خرید بر اساس دسته</h2>
            <div className="side-nav-chips">
              {(categories.data ?? []).slice(0, 6).map((category) => (
                <NavLink key={category.id} to={categoryPath(category)} onClick={onClose}>
                  {category.name}
                </NavLink>
              ))}
            </div>
          </section>
        ) : null}

        <nav className="side-nav-links" aria-label="ناوبری اصلی">
          {mainLinks.map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              end={link.end}
              onClick={onClose}
              className={({ isActive }) => (isActive ? 'active' : undefined)}
            >
              <span className="side-nav-icon" aria-hidden="true"><Icon name={link.icon} size={20} /></span>
              <span>
                <strong>{link.label}</strong>
                {link.hint ? <small>{link.hint}</small> : null}
              </span>
            </NavLink>
          ))}
        </nav>

        {installAvailability !== 'installed' ? (
          <section className="side-nav-install" aria-label="نصب فروشگاه">
            <button type="button" className="button button-secondary full-width" onClick={() => {
              if (installAvailability !== 'promptable') {
                setShowInstallHelp((current) => !current);
                return;
              }
              void requestAppInstall().then((result) => {
                setInstallAvailability(getInstallAvailability());
                if (result !== 'accepted') setShowInstallHelp(true);
              });
            }}>
              نصب فروشگاه روی گوشی
            </button>
            {showInstallHelp ? <p role="status">
              {/iphone|ipad|ipod/i.test(navigator.userAgent)
                ? 'در Safari دکمهٔ اشتراک‌گذاری را بزنید و «افزودن به صفحهٔ اصلی» را انتخاب کنید.'
                : 'از منوی بیشترِ مرورگر، «نصب برنامه» یا «افزودن به صفحهٔ اصلی» را انتخاب کنید.'}
            </p> : null}
          </section>
        ) : null}

        <div className="side-nav-foot">
          <nav aria-label="حساب کاربری">
            {accountLinks.map((link) => (
              <NavLink key={link.to} to={link.to} onClick={onClose}>
                <Icon name={link.icon} size={20} />
                {link.label}
              </NavLink>
            ))}
          </nav>
          <button type="button" className="button button-secondary full-width" onClick={toggle}>
            <Icon name={theme === 'dark' ? 'Sun' : 'Moon'} size={20} />
            {theme === 'dark' ? 'حالت روشن' : 'حالت تیره'}
          </button>
        </div>
      </div>
    </div>
  );
}
