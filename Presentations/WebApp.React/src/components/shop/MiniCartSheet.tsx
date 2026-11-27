// skill: bottom-sheet + glass-neumorphism
// Mobile cart preview. Opens from the header cart button below 768px; the desktop header
// keeps the plain /cart link. Drag the handle down (or press Escape, or tap the backdrop)
// to dismiss. Focus is trapped while open and restored on close.
import { useEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { Link } from 'react-router-dom';
import { Icon } from '../../icons/Icon';
import { formatMoney } from '../ui/Price';
import { useCart } from '../../state/CartProvider';
import { formatQuantity } from '../../lib/quantity';
import { mediaUrl } from '../../lib/site';
import styles from './MiniCartSheet.module.css';

export interface MiniCartSheetProps {
  open: boolean;
  onClose: () => void;
}

const DISMISS_AFTER = 96;

export function MiniCartSheet({ open, onClose }: MiniCartSheetProps) {
  const { cart, busy, setQuantity, remove } = useCart();
  const sheetRef = useRef<HTMLDivElement | null>(null);
  const startY = useRef<number | null>(null);
  const [dragY, setDragY] = useState(0);
  const [dragging, setDragging] = useState(false);

  useEffect(() => {
    if (!open) return;
    const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const sheet = sheetRef.current;
    sheet?.querySelector<HTMLElement>('a, button')?.focus();

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        onClose();
        return;
      }
      if (event.key !== 'Tab' || !sheet) return;

      const focusable = Array.from(sheet.querySelectorAll<HTMLElement>('a, button')).filter(
        (element) => !element.hasAttribute('disabled'),
      );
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
      previous?.focus();
    };
  }, [open, onClose]);

  // Reset the drag offset whenever the sheet opens or closes.
  useEffect(() => {
    if (!open) {
      setDragY(0);
      setDragging(false);
      startY.current = null;
    }
  }, [open]);

  if (!open) return null;

  const itemCount = cart.items.length;

  return createPortal(
    <div className={styles.backdrop} onClick={onClose}>
      <div
        ref={sheetRef}
        className={styles.sheet}
        role="dialog"
        aria-modal="true"
        aria-labelledby="mini-cart-title"
        style={{
          transform: `translateY(${dragY}px)`,
          transition: dragging ? 'none' : undefined,
        }}
        onClick={(event) => event.stopPropagation()}
      >
        <div
          className={styles.handleArea}
          role="presentation"
          onPointerDown={(event) => {
            startY.current = event.clientY;
            setDragging(true);
            try {
              event.currentTarget.setPointerCapture(event.pointerId);
            } catch {
              /* capture is best effort */
            }
          }}
          onPointerMove={(event) => {
            if (startY.current === null) return;
            setDragY(Math.max(0, event.clientY - startY.current));
          }}
          onPointerUp={() => {
            const shouldClose = dragY > DISMISS_AFTER;
            startY.current = null;
            setDragging(false);
            if (shouldClose) {
              onClose();
            } else {
              setDragY(0);
            }
          }}
          onPointerCancel={() => {
            startY.current = null;
            setDragging(false);
            setDragY(0);
          }}
        >
          <span className={styles.handle} aria-hidden="true" />
        </div>

        <div className={styles.head}>
          <h2 id="mini-cart-title" className={styles.title}>
            سبد خرید{itemCount > 0 ? ` (${itemCount})` : ''}
          </h2>
          <button type="button" className={styles.close} aria-label="بستن سبد خرید" onClick={onClose}>
            <Icon name="Close" size={20} />
          </button>
        </div>

        <div className={styles.body}>
          {cart.items.length === 0 ? (
            <p className={styles.empty}>سبد خرید شما خالی است.</p>
          ) : (
            <ul className={styles.lines}>
              {cart.items.map((line) => {
                const step = Math.max(1, Math.round(line.product.quantityPolicy?.step ?? 1));
                return (
                  <li key={line.id} className={styles.line}>
                    {line.product.imageUrl ? (
                      <img
                        className={styles.thumb}
                        src={mediaUrl(line.product.imageUrl)}
                        alt=""
                        loading="lazy"
                        decoding="async"
                        width={56}
                        height={56}
                      />
                    ) : (
                      <span className={styles.thumb} aria-hidden="true" />
                    )}

                    <div className={styles.lineBody}>
                      <Link className={styles.lineName} to={`/products/${encodeURIComponent(line.product.id)}`} onClick={onClose}>
                        {line.product.name}
                      </Link>
                      <span className={styles.lineMeta}>
                        {formatQuantity(line.quantity, line.product.quantityPolicy, line.product.unit)}
                      </span>
                      <span className={styles.lineMeta}>{formatMoney(line.lineTotal, cart.currency)}</span>
                    </div>

                    <div className={styles.lineActions}>
                      <button
                        type="button"
                        className={styles.remove}
                        disabled={busy}
                        aria-label={`حذف ${line.product.name} از سبد`}
                        onClick={() => void remove(line.id)}
                      >
                        حذف
                      </button>
                      <button
                        type="button"
                        className={styles.remove}
                        disabled={busy || line.quantity <= step}
                        aria-label={`کاهش ${line.product.name}`}
                        onClick={() => void setQuantity(line.id, line.quantity - step)}
                      >
                        −
                      </button>
                      <button
                        type="button"
                        className={styles.remove}
                        disabled={busy}
                        aria-label={`افزایش ${line.product.name}`}
                        onClick={() => void setQuantity(line.id, line.quantity + step)}
                      >
                        +
                      </button>
                    </div>
                  </li>
                );
              })}
            </ul>
          )}
        </div>

        <div className={styles.footer}>
          <dl className={styles.totalRow}>
            <dt>مبلغ قابل پرداخت</dt>
            <dd>{formatMoney(cart.subtotal - cart.discount, cart.currency)}</dd>
          </dl>
          <div className={styles.actions}>
            <Link to="/cart" onClick={onClose}>
              ویرایش سبد
            </Link>
            <Link className={styles.primaryAction} to="/checkout" onClick={onClose}>
              ادامه خرید
            </Link>
          </div>
        </div>
      </div>
    </div>,
    document.body,
  );
}
