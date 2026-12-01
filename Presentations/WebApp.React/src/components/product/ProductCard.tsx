// skill: card-system + glass-neumorphism + button-system
// 24px padding, inner gaps smaller than the edge, one loud element (the price), a 1px
// edge with a soft lift, and exactly one full-width 48px primary action. Badges and the
// stock line are derived from fields the API already returns.
import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import type { Product } from '../../api/types';
import { Icon } from '../../icons/Icon';
import { useCart } from '../../state/CartProvider';
import { Button } from '../ui/Button';
import { ImageActions } from '../ui/ImageActions';
import { Price, formatMoney } from '../ui/Price';
import { formatQuantity, minimumOrderAmount } from '../../lib/quantity';
import { mediaUrl } from '../../lib/site';
import styles from './ProductCard.module.css';

/** Discount percentage derived from the two prices the API returns; null when there is none. */
function discountPercent(price: number, original?: number | null): number | null {
  if (original === null || original === undefined || original <= price || original <= 0) return null;
  const percent = Math.round((1 - price / original) * 100);
  return percent >= 1 && percent <= 99 ? percent : null;
}

/**
 * The header cart badge lives in Header.tsx, which is outside this batch. Adding the
 * class here makes the count react to this add; Batch 8 moves the trigger into the header.
 */
function bounceCartBadge() {
  const badge = document.querySelector<HTMLElement>('.nav-badge');
  if (!badge) return;
  badge.classList.remove('is-bouncing');
  void badge.offsetWidth; // restart the animation
  badge.classList.add('is-bouncing');
  window.setTimeout(() => badge.classList.remove('is-bouncing'), 500);
}

export function ProductCard({ product }: { product: Product }) {
  const { add, busy } = useCart();
  const [message, setMessage] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [justAdded, setJustAdded] = useState(false);
  const addedTimer = useRef<number | null>(null);

  useEffect(
    () => () => {
      if (addedTimer.current !== null) window.clearTimeout(addedTimer.current);
    },
    [],
  );

  // The quick add uses the minimum the admin configured: 100 grams for weight, one piece otherwise.
  const quickAddQuantity = product.quantityPolicy?.byWeight ? product.quantityPolicy.minimumQuantity : 1;

  const stock = typeof product.stockQuantity === 'number' ? product.stockQuantity : null;
  const soldOut = !product.available || (stock !== null && stock <= 0);
  // D1: the loud number is what the shopper pays for the minimum order, not the unit price.
  const minimumAmount = minimumOrderAmount(product.price, product.quantityPolicy);
  const minimumOriginal =
    product.originalPrice === null || product.originalPrice === undefined
      ? null
      : minimumOrderAmount(product.originalPrice, product.quantityPolicy);
  const discount = discountPercent(minimumAmount, minimumOriginal);
  const perKilogram =
    typeof product.pricePerKilogram === 'number' && product.pricePerKilogram > 0
      ? formatMoney(product.pricePerKilogram, product.currency)
      : null;

  async function handleAdd() {
    setMessage(null);
    setAdding(true);
    try {
      const result = await add(product, quickAddQuantity);
      if (!result) return;
      setMessage(result === 'queued'
        ? `${formatQuantity(quickAddQuantity, product.quantityPolicy, product.unit)} پس از اتصال به سبد افزوده می‌شود.`
        : `${formatQuantity(quickAddQuantity, product.quantityPolicy, product.unit)} به سبد خرید اضافه شد.`);
      if (result === 'added') {
        setJustAdded(true);
        bounceCartBadge();
        if (addedTimer.current !== null) window.clearTimeout(addedTimer.current);
        addedTimer.current = window.setTimeout(() => setJustAdded(false), 1200);
      }
    } finally {
      setAdding(false);
    }
  }

  return (
    <article className={styles.card}>
      <div className={styles.media}>
        <Link to={`/products/${encodeURIComponent(product.id)}`} className={styles.mediaLink} aria-label={product.name}>
          {product.imageUrl ? (
            <img
              className={styles.image}
              src={mediaUrl(product.imageUrl)}
              alt={product.name}
              loading="lazy"
              decoding="async"
              width={320}
              height={240}
            />
          ) : (
            <span className={styles.fallback} aria-hidden="true">
              <Icon name="Wheat" size={24} />
            </span>
          )}
        </Link>

        <div className={styles.badges}>
          {product.badge ? <span className={styles.badge}>{product.badge}</span> : null}
          {discount !== null ? (
            <span className={`${styles.badge} ${styles.badgeDiscount}`}>{discount.toLocaleString('fa-IR')}٪ تخفیف</span>
          ) : null}
          {soldOut ? <span className={`${styles.badge} ${styles.badgeMuted}`}>ناموجود</span> : null}
        </div>

        <div className={styles.quickActions}>
          <ImageActions productId={product.id} productName={product.name} />
        </div>

        {justAdded ? (
          <span className={styles.successMark} aria-hidden="true">
            <Icon name="Success" size={24} />
          </span>
        ) : null}
      </div>

      <div className={styles.body}>
        <Link to={`/products/${encodeURIComponent(product.id)}`} className={styles.title}>
          {product.name}
        </Link>

        <div className={styles.meta}>
          <span>
            {product.quantityPolicy?.byWeight
              ? `حداقل ${formatQuantity(quickAddQuantity, product.quantityPolicy, product.unit)}`
              : product.unit}
          </span>
          {perKilogram ? <span className={styles.perKg}>{perKilogram} در کیلوگرم</span> : null}
        </div>

        <Price amount={minimumAmount} original={minimumOriginal} currency={product.currency} />

        <span className={`${styles.stock} ${soldOut ? styles.stockOut : ''}`.trim()}>
          <span className={styles.stockDot} aria-hidden="true" />
          {soldOut ? 'ناموجود' : 'موجود در انبار'}
        </span>

        <div className={styles.actions}>
          <Button
            block
            variant="glass"
            icon={<Icon name={soldOut ? 'Info' : 'Cart'} size={20} />}
            disabled={soldOut || busy}
            loading={adding}
            onClick={handleAdd}
          >
            {soldOut
              ? 'اطلاع از موجودی'
              : `افزودن حداقل ${formatQuantity(quickAddQuantity, product.quantityPolicy, product.unit)}`}
          </Button>
        </div>

        {message ? (
          <p className={styles.message} role="status">
            {message}
          </p>
        ) : null}
      </div>
    </article>
  );
}
