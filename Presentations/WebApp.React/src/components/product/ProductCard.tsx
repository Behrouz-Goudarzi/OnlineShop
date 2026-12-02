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
import { useProductStories } from '../../hooks/useProductStories';
import { useStoryViewer } from '../story/StoryViewerProvider';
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
  const { add, busy, cart } = useCart();
  const stories = useProductStories(product.id);
  const storyViewer = useStoryViewer();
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

  // The quick add always uses the minimum/default amount configured by the administrator.
  const quickAddQuantity = Math.max(1, product.quantityPolicy?.minimumQuantity ?? 1);
  const inCartQuantity = cart.items.find((line) => line.product.id === product.id)?.quantity ?? 0;
  const nextTier = product.quantityPolicy?.discountTiers?.find((tier) => tier.minimumQuantity > inCartQuantity + quickAddQuantity);
  const amountToNextTier = nextTier ? nextTier.minimumQuantity - inCartQuantity - quickAddQuantity : 0;

  const stock = typeof product.stockQuantity === 'number' ? product.stockQuantity : null;
  const soldOut = !product.available || (stock !== null && stock <= 0);
  const maximum = Math.max(0, Math.min(product.quantityPolicy?.maximumQuantity ?? Number.MAX_SAFE_INTEGER, stock ?? Number.MAX_SAFE_INTEGER));
  const remaining = Math.max(0, maximum - inCartQuantity);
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

        {stories.length > 0 ? <div className={styles.storyIndicators} aria-label={`استوری‌های مرتبط با ${product.name}`}>
          {stories.slice(0, 3).map((story) => <button key={story.id} type="button" title={story.title} aria-label={`دیدن استوری ${story.title}`} onClick={() => storyViewer.open(story.slug, { list: stories })}>
            {story.coverImageUrl ? <img src={mediaUrl(story.coverImageUrl)} alt="" loading="lazy" decoding="async" width={32} height={32} /> : <Icon name="Recipes" size={16} />}
          </button>)}
        </div> : null}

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
          <span>مقدار پیش‌فرض: {formatQuantity(quickAddQuantity, product.quantityPolicy, product.unit)}</span>
          {perKilogram ? <span className={styles.perKg}>{perKilogram} در کیلوگرم</span> : null}
        </div>

        {product.quantityPolicy?.discountTiers?.length ? <div className={styles.tiers} aria-label="پله‌های تخفیف واقعی">
          {product.quantityPolicy.discountTiers.slice(0, 3).map((tier) => <span key={`${tier.minimumQuantity}-${tier.percent}`} className={inCartQuantity >= tier.minimumQuantity ? styles.tierActive : ''}>{formatQuantity(tier.minimumQuantity, product.quantityPolicy, product.unit)} · {tier.percent.toLocaleString('fa-IR')}٪</span>)}
        </div> : null}
        {nextTier ? <small className={styles.nextTier}>پس از افزودن مقدار پیش‌فرض، {formatQuantity(amountToNextTier, product.quantityPolicy, product.unit)} تا تخفیف بعدی باقی می‌ماند.</small> : null}
        {inCartQuantity > 0 ? <small className={styles.inCart}>در سبد: {formatQuantity(inCartQuantity, product.quantityPolicy, product.unit)} · امکان افزودن {formatQuantity(remaining, product.quantityPolicy, product.unit)}</small> : null}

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
            disabled={soldOut || busy || remaining < quickAddQuantity}
            loading={adding}
            onClick={handleAdd}
          >
            {soldOut
              ? 'اطلاع از موجودی'
              : remaining < quickAddQuantity ? 'سقف موجودی در سبد است' : `افزودن ${formatQuantity(quickAddQuantity, product.quantityPolicy, product.unit)}`}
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
