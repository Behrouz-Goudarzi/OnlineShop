// skill: bottom-navigation
// The "more" sheet is a small storefront, not a link dump: cart and order tiles, the
// categories people actually browse, then the remaining destinations in a compact grid.
import { useEffect, useRef } from 'react';
import { Link } from 'react-router-dom';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { useAsync } from '../../hooks/useAsync';
import { Icon, type IconName } from '../../icons/Icon';
import { useCart } from '../../state/CartProvider';
import { isSwipeDown } from '../../hooks/touchGesture';

export interface SheetLink {
  to: string;
  label: string;
  icon: IconName;
}

export function MoreSheet({ links, onClose }: { links: SheetLink[]; onClose: () => void }) {
  const panelRef = useRef<HTMLDivElement | null>(null);
  const handleStart = useRef<number | null>(null);
  const { itemCount } = useCart();
  const categories = useAsync((signal) => listCategories(signal), []);

  useEffect(() => {
    const panel = panelRef.current;
    panel?.querySelector<HTMLElement>('a, button')?.focus();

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

      if (event.shiftKey && document.activeElement === first) {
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
    };
  }, [onClose]);

  return (
    <div className="sheet-backdrop" onClick={onClose}>
      <div
        className="sheet"
        role="dialog"
        aria-modal="true"
        aria-labelledby="more-sheet-title"
        ref={panelRef}
        onClick={(event) => event.stopPropagation()}
      >
        <button
          type="button"
          className="sheet-handle"
          aria-label="بستن منو با کشیدن به پایین"
          onPointerDown={(event) => {
            handleStart.current = event.pointerType === 'touch' ? event.clientY : null;
            if (event.pointerType === 'touch') event.currentTarget.setPointerCapture(event.pointerId);
          }}
          onPointerUp={(event) => {
            const start = handleStart.current;
            handleStart.current = null;
            if (start !== null && isSwipeDown(start, event.clientY)) onClose();
          }}
          onClick={onClose}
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
              <Link key={category.id} to={`/categories/${encodeURIComponent(category.id)}`} onClick={onClose}>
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

        <button type="button" className="button button-secondary full-width" onClick={onClose}>
          بستن
        </button>
      </div>
    </div>
  );
}
