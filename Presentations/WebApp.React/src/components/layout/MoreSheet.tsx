// skill: bottom-navigation
// The "more" sheet is a small storefront, not a link dump: cart and order tiles, the
// categories people actually browse, then the remaining destinations in a compact grid.
import { useEffect, useRef, useState, type CSSProperties, type PointerEvent as ReactPointerEvent } from 'react';
import { Link } from 'react-router-dom';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { categoryPath } from '../../lib/publicPaths';
import { useAsync } from '../../hooks/useAsync';
import { Icon, type IconName } from '../../icons/Icon';
import { useCart } from '../../state/CartProvider';
import { InstallPrompt } from '../pwa/InstallPrompt';

export interface SheetLink {
  to: string;
  label: string;
  icon: IconName;
}

export function MoreSheet({ links, onClose }: { links: SheetLink[]; onClose: () => void }) {
  const panelRef = useRef<HTMLDivElement | null>(null);
  const handleStart = useRef<number | null>(null);
  const settleTimer = useRef<number | null>(null);
  const dragOffset = useRef(0);
  const [dragY, setDragY] = useState(0);
  const [settling, setSettling] = useState(false);
  const [dragging, setDragging] = useState(false);
  const { itemCount } = useCart();
  const categories = useAsync((signal) => listCategories(signal), []);

  function onHandleDown(event: ReactPointerEvent<HTMLDivElement>) {
    if (!(event.target instanceof Element) || !event.target.closest('.sheet-handle, #more-sheet-title')) return;
    handleStart.current = event.clientY;
    dragOffset.current = 0;
    setDragging(true);
    setSettling(false);
    if (typeof event.currentTarget.setPointerCapture === 'function') {
      event.currentTarget.setPointerCapture(event.pointerId);
    }
  }

  function onHandleMove(event: ReactPointerEvent<HTMLDivElement>) {
    const start = handleStart.current;
    if (start === null) return;
    dragOffset.current = Math.max(0, event.clientY - start);
    setDragY(dragOffset.current);
  }

  function onHandleUp() {
    if (handleStart.current === null) return;
    handleStart.current = null;
    setDragging(false);
    if (dragOffset.current >= 96) {
      onClose();
      return;
    }
    setSettling(true);
    setDragY(0);
    dragOffset.current = 0;
    if (settleTimer.current !== null) window.clearTimeout(settleTimer.current);
    settleTimer.current = window.setTimeout(() => { setSettling(false); settleTimer.current = null; }, 260);
  }

  function onHandleCancel() {
    if (handleStart.current === null) return;
    handleStart.current = null;
    dragOffset.current = 0;
    setDragging(false);
    setSettling(true);
    setDragY(0);
    if (settleTimer.current !== null) window.clearTimeout(settleTimer.current);
    settleTimer.current = window.setTimeout(() => { setSettling(false); settleTimer.current = null; }, 260);
  }

  useEffect(() => {
    const panel = panelRef.current;
    panel?.focus();

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        onClose();
        return;
      }
      if (event.key !== 'Tab' || !panel) return;

      const focusable = Array.from(panel.querySelectorAll<HTMLElement>('a, button'));
      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (!first || !last) return;

      if (!focusable.includes(document.activeElement as HTMLElement)) {
        event.preventDefault();
        (event.shiftKey ? last : first).focus();
      } else if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };

    document.addEventListener('keydown', onKeyDown);
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    return () => {
      document.removeEventListener('keydown', onKeyDown);
      document.body.style.overflow = previousOverflow;
      if (settleTimer.current !== null) {
        window.clearTimeout(settleTimer.current);
        settleTimer.current = null;
      }
    };
  }, [onClose]);

  return (
    <div className="sheet-backdrop" onClick={onClose}>
      <div
        className={`sheet${settling ? ' is-settling' : ''}${dragging ? ' is-dragging' : ''}`}
        style={{ '--sheet-drag-y': `${dragY}px` } as CSSProperties}
        role="dialog"
        aria-modal="true"
        aria-labelledby="more-sheet-title"
        tabIndex={-1}
        ref={panelRef}
        onClick={(event) => event.stopPropagation()}
        onPointerDown={onHandleDown}
        onPointerMove={onHandleMove}
        onPointerUp={onHandleUp}
        onPointerCancel={onHandleCancel}
      >
        <div
          className="sheet-handle"
          aria-hidden="true"
        />
        <h2 id="more-sheet-title">همهٔ فروشگاه</h2>

        <div className="sheet-tiles">
          <Link to="/cart" className="sheet-tile" onClick={onClose}>
            <Icon name="Cart" />
            <strong>{itemCount > 0 ? `${itemCount} کالا` : 'خالی'}</strong>
            <small>سبد خرید</small>
          </Link>
          <Link to="/orders" className="sheet-tile" onClick={onClose}>
            <Icon name="Box" />
            <strong>پیگیری</strong>
            <small>سفارش‌ها</small>
          </Link>
          <Link to="/wishlist" className="sheet-tile" onClick={onClose}>
            <Icon name="Heart" />
            <strong>نگه‌داشته</strong>
            <small>ذخیره‌شده‌ها</small>
          </Link>
        </div>

        {(categories.data ?? []).length > 0 ? (
          <div className="sheet-chips" aria-label="دسته‌بندی‌ها">
            {(categories.data ?? []).slice(0, 8).map((category) => (
              <Link key={category.id} to={categoryPath(category)} onClick={onClose}>
                {category.name}
              </Link>
            ))}
          </div>
        ) : null}

        <nav aria-label="مقصدهای بیشتر" className="sheet-links">
          {links.map((link) => (
            <Link key={link.to} to={link.to} className="sheet-item" onClick={onClose}>
              <Icon name={link.icon} size={20} />
              <span>{link.label}</span>
            </Link>
          ))}
        </nav>

        <InstallPrompt persistent />
        <button type="button" className="button button-secondary full-width" onClick={onClose}>
          بستن
        </button>
      </div>
    </div>
  );
}
