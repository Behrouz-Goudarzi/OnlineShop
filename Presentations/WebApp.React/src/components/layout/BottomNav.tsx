// skill: bottom-navigation
// Four destinations plus More - never a sixth tap. Search is its own destination, the bar
// hides while the user reads, and every control is at least 48x48px.
import { useCallback, useRef, useState } from 'react';
import { NavLink } from 'react-router-dom';
import { useHideOnScroll } from '../../hooks/useHideOnScroll';
import { MoreSheet, type SheetLink } from './MoreSheet';

const primary = [
  { to: '/', label: 'خانه', icon: '🏠', end: true },
  { to: '/categories', label: 'دسته‌ها', icon: '🧺' },
  { to: '/search', label: 'جست‌وجو', icon: '🔍' },
  { to: '/wishlist', label: 'ذخیره', icon: '❤️' }
];

const overflow: SheetLink[] = [
  { to: '/stories', label: 'دستور پخت‌ها', icon: '🍲' },
  { to: '/offers', label: 'پیشنهادهای ویژه', icon: '🏷️' },
  { to: '/cart', label: 'سبد خرید', icon: '🛒' },
  { to: '/compare', label: 'مقایسه محصولات', icon: '⚖️' },
  { to: '/orders', label: 'سفارش‌های من', icon: '📦' },
  { to: '/account', label: 'حساب کاربری', icon: '👤' }
];

export function BottomNav() {
  const hidden = useHideOnScroll();
  const [open, setOpen] = useState(false);
  const moreRef = useRef<HTMLButtonElement | null>(null);

  const close = useCallback(() => {
    setOpen(false);
    moreRef.current?.focus();
  }, []);

  return (
    <>
      <nav className={`bottom-navigation${hidden && !open ? ' is-hidden' : ''}`} aria-label="ناوبری موبایل">
        {primary.map((item) => (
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
      {open ? <MoreSheet links={overflow} onClose={close} /> : null}
    </>
  );
}
