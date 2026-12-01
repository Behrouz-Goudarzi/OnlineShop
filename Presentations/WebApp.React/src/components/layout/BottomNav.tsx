// skill: bottom-navigation
// Four destinations plus More - never a sixth tap. Search is a button that opens the
// same full-screen search as the header, rising from the bar the shopper tapped.
import { useCallback, useEffect, useRef, useState } from 'react';
import { NavLink } from 'react-router-dom';
import { useHideOnScroll } from '../../hooks/useHideOnScroll';
import { isSwipeUp } from '../../hooks/touchGesture';
import { Icon, type IconName } from '../../icons/Icon';
import { accountLinks, mainLinks } from '../../navigation/links';
import { useSearchOverlay } from '../search/SearchOverlay';
import { MoreSheet, type SheetLink } from './MoreSheet';

const primary: { to: string; label: string; icon: IconName; end?: boolean }[] = [
  { to: '/', label: 'خانه', icon: 'Home', end: true },
  { to: '/categories', label: 'دسته‌ها', icon: 'Basket' },
  { to: '/wishlist', label: 'ذخیره', icon: 'Heart' }
];

const sheetLinks: SheetLink[] = [...mainLinks.filter((link) => !['/', '/categories', '/wishlist'].includes(link.to)), ...accountLinks]
  .map((link) => ({ to: link.to, label: link.label, icon: link.icon }));

export function BottomNav() {
  const hidden = useHideOnScroll();
  const [open, setOpen] = useState(false);
  const moreRef = useRef<HTMLButtonElement | null>(null);
  const navRef = useRef<HTMLElement | null>(null);
  const moreTouchStart = useRef<number | null>(null);
  const search = useSearchOverlay();

  // D6: fixed bars elsewhere read this variable instead of guessing the bar height, so a
  // hidden nav leaves no dead band. The bar is display:none on desktop, which writes 0px.
  useEffect(() => {
    const nav = navRef.current;
    if (!nav) return;
    const root = document.documentElement;
    const visible = !hidden || open;
    const apply = () => {
      root.style.setProperty('--bottom-nav-space', visible ? `${nav.offsetHeight}px` : '0px');
    };
    apply();
    const observer = new ResizeObserver(apply);
    observer.observe(nav);
    return () => {
      observer.disconnect();
      root.style.removeProperty('--bottom-nav-space');
    };
  }, [hidden, open]);

  const close = useCallback(() => {
    setOpen(false);
    moreRef.current?.focus();
  }, []);

  return (
    <>
      <nav ref={navRef} className={`bottom-navigation${hidden && !open ? ' is-hidden' : ''}`} aria-label="ناوبری موبایل">
        {primary.slice(0, 2).map((item) => (
          <NavLink key={item.to} to={item.to} end={item.end} viewTransition>
            <Icon name={item.icon} />
            <small>{item.label}</small>
          </NavLink>
        ))}
        <button type="button" onClick={() => search.open('bottom')} aria-label="جست‌وجو در فروشگاه">
          <Icon name="Search" />
          <small>جست‌وجو</small>
        </button>
        {primary.slice(2).map((item) => (
          <NavLink key={item.to} to={item.to} end={item.end} viewTransition>
            <Icon name={item.icon} />
            <small>{item.label}</small>
          </NavLink>
        ))}
        <button
          ref={moreRef}
          type="button"
          className={open ? 'is-open' : undefined}
          aria-haspopup="dialog"
          aria-expanded={open}
          onClick={() => setOpen(true)}
          onPointerDown={(event) => {
            moreTouchStart.current = event.pointerType === 'touch' ? event.clientY : null;
            if (event.pointerType === 'touch') event.currentTarget.setPointerCapture(event.pointerId);
          }}
          onPointerUp={(event) => {
            const start = moreTouchStart.current;
            moreTouchStart.current = null;
            if (start !== null && isSwipeUp(start, event.clientY)) setOpen(true);
          }}
        >
          <Icon name="More" />
          <small>بیشتر</small>
        </button>
      </nav>
      {open ? <MoreSheet links={sheetLinks} onClose={close} /> : null}
    </>
  );
}
