// skill: bottom-navigation
// Four destinations plus More - never a sixth tap. Search is a button that opens the
// same full-screen search as the header, rising from the bar the shopper tapped.
import { useCallback, useRef, useState } from 'react';
import { NavLink } from 'react-router-dom';
import { useHideOnScroll } from '../../hooks/useHideOnScroll';
import { accountLinks, mainLinks } from '../../navigation/links';
import { useSearchOverlay } from '../search/SearchOverlay';
import { MoreSheet, type SheetLink } from './MoreSheet';

const primary = [
  { to: '/', label: 'خانه', icon: '🏠', end: true },
  { to: '/categories', label: 'دسته‌ها', icon: '🧺' },
  { to: '/wishlist', label: 'ذخیره', icon: '❤️' }
];

const sheetLinks: SheetLink[] = [...mainLinks.filter((link) => !['/', '/categories', '/wishlist'].includes(link.to)), ...accountLinks]
  .map((link) => ({ to: link.to, label: link.label, icon: link.icon }));

export function BottomNav() {
  const hidden = useHideOnScroll();
  const [open, setOpen] = useState(false);
  const moreRef = useRef<HTMLButtonElement | null>(null);
  const search = useSearchOverlay();

  const close = useCallback(() => {
    setOpen(false);
    moreRef.current?.focus();
  }, []);

  return (
    <>
      <nav className={`bottom-navigation${hidden && !open ? ' is-hidden' : ''}`} aria-label="ناوبری موبایل">
        {primary.slice(0, 2).map((item) => (
          <NavLink key={item.to} to={item.to} end={item.end} viewTransition>
            <span aria-hidden="true">{item.icon}</span>
            <small>{item.label}</small>
          </NavLink>
        ))}
        <button type="button" onClick={() => search.open('bottom')} aria-label="جست‌وجو در فروشگاه">
          <span aria-hidden="true">🔍</span>
          <small>جست‌وجو</small>
        </button>
        {primary.slice(2).map((item) => (
          <NavLink key={item.to} to={item.to} end={item.end} viewTransition>
            <span aria-hidden="true">{item.icon}</span>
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
        >
          <span aria-hidden="true">⋯</span>
          <small>بیشتر</small>
        </button>
      </nav>
      {open ? <MoreSheet links={sheetLinks} onClose={close} /> : null}
    </>
  );
}
