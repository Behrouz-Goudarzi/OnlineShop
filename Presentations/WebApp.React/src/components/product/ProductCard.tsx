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
import { Price } from '../ui/Price';
import { formatQuantity, isLowStock, minimumOrderAmount } from '../../lib/quantity';
import { mediaUrl } from '../../lib/site';
import { productDetailPath } from '../../lib/productUrl';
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
  const { add, busy, cart, setQuantity, remove } = useCart();
  const stories = useProductStories(product.id);
  const storyViewer = useStoryViewer();
  const [message, setMessage] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [justAdded, setJustAdded] = useState(false);
  const addedTimer = useRef<number | null>(null);
  const messageTimer = useRef<number | null>(null);

  useEffect(
    () => () => {
      if (addedTimer.current !== null) window.clearTimeout(addedTimer.current);
      if (messageTimer.current !== null) window.clearTimeout(messageTimer.current);
    },
    [],
  );

  // The quick add always uses the minimum/default amount configured by the administrator.
  const quickAddQuantity = Math.max(1, product.quantityPolicy?.minimumQuantity ?? 1);
  const cartLine = cart.items.find((line) => line.product.id === product.id);
  const inCartQuantity = cartLine?.quantity ?? 0;
  const discountTiers = [...(product.quantityPolicy?.discountTiers ?? [])].sort((a, b) => a.minimumQuantity - b.minimumQuantity);
  const activeTier = [...discountTiers].reverse().find((tier) => inCartQuantity >= tier.minimumQuantity);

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
  // Apply the server-configured quantity tier once the cart quantity qualifies.
  const displayedAmount = activeTier ? Math.round(minimumAmount * (1 - activeTier.percent / 100)) : minimumAmount;
  const displayedOriginal = activeTier
    ? Math.max(minimumAmount, minimumOriginal ?? minimumAmount)
    : minimumOriginal;
  const discount = discountPercent(displayedAmount, displayedOriginal);

  async function handleAdd() {
    setMessage(null);
    setAdding(true);
    try {
      const result = await add(product, quickAddQuantity);
      if (!result) return;
      showMessage(result === 'queued'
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

  function showMessage(text: string) {
    setMessage(text);
    if (messageTimer.current !== null) window.clearTimeout(messageTimer.current);
    messageTimer.current = window.setTimeout(() => setMessage(null), 2600);
  }

  async function changeCartQuantity(delta: -1 | 1) {
    if (!cartLine || busy) return;
    const next = inCartQuantity + delta * quickAddQuantity;
    if (next <= 0) {
      if (await remove(cartLine.id)) showMessage('کالا از سبد خرید حذف شد.');
      return;
    }
    if (next > maximum) return;
    if (await setQuantity(cartLine.id, next)) showMessage(`مقدار سبد به ${formatQuantity(next, product.quantityPolicy, product.unit)} تغییر کرد.`);
  }

  return (
    <article className={styles.card}>
      <div className={styles.media}>
        <Link to={productDetailPath(product)} className={styles.mediaLink} aria-label={product.name}>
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
        </div>

        <div className={styles.quickActions}>
          <ImageActions productId={product.id} productName={product.name} />
        </div>

        {stories.length ? <div className={styles.storyLinks} aria-label="داستان‌های مرتبط با محصول">
          {stories.slice(0, 3).map((story) => <button key={story.id} className={styles.storyLink} type="button" aria-label={`دیدن استوری ${story.title}`} title={story.title} onClick={() => storyViewer.open(story.slug, { list: stories })}>
            {story.coverImageUrl ? <img src={mediaUrl(story.coverImageUrl)} alt="" loading="lazy" decoding="async" width={36} height={36} /> : <Icon name="Recipes" size={20} />}
          </button>)}
        </div> : null}

        {justAdded ? (
          <span className={styles.successMark} aria-hidden="true">
            <Icon name="Success" size={24} />
          </span>
        ) : null}
      </div>

      <div className={styles.body}>
        <Link to={productDetailPath(product)} className={styles.title}>
          {product.name}
        </Link>

        <div className={styles.meta}>
          <span>{product.quantityPolicy?.byWeight ? 'بسته' : 'هر واحد'}: {formatQuantity(quickAddQuantity, product.quantityPolicy, product.unit)}</span>
        </div>

        <div className={styles.tiers} aria-label={discountTiers.length ? 'تخفیف پلکانی' : undefined} aria-hidden={discountTiers.length ? undefined : true}>
          {discountTiers.length ? <>
            <strong>تخفیف پلکانی</strong>
            {discountTiers.slice(0, 2).map((tier) => <span key={`${tier.minimumQuantity}-${tier.percent}`} className={inCartQuantity >= tier.minimumQuantity ? styles.tierActive : ''}>{formatQuantity(tier.minimumQuantity, product.quantityPolicy, product.unit)}: {tier.percent.toLocaleString('fa-IR')}٪</span>)}
          </> : null}
        </div>

        <Price amount={displayedAmount} original={displayedOriginal} currency={product.currency} />

        <span className={`${styles.stock} ${soldOut ? styles.stockOut : ''}`.trim()}>
          <span className={styles.stockDot} aria-hidden="true" />
          {soldOut ? 'ناموجود' : isLowStock(stock, quickAddQuantity)
            ? `موجودی محدود؛ فقط ${formatQuantity(stock, product.quantityPolicy, product.unit)} باقی مانده`
            : 'موجود در انبار'}
        </span>

        {!cartLine ? <div className={styles.actions}>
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
              : remaining < quickAddQuantity ? 'اتمام موجودی قابل سفارش' : `افزودن ${formatQuantity(quickAddQuantity, product.quantityPolicy, product.unit)}`}
          </Button>
        </div> : null}

        {inCartQuantity > 0 ? <div className={styles.cartControls} aria-label={`مقدار ${product.name} در سبد`}>
          <span>در سبد: {formatQuantity(inCartQuantity, product.quantityPolicy, product.unit)}</span>
          <button type="button" aria-label={`کاهش ${product.name} در سبد`} disabled={busy} onClick={() => void changeCartQuantity(-1)}>−</button>
          <button type="button" aria-label={`افزایش ${product.name} در سبد`} disabled={busy || remaining < quickAddQuantity} onClick={() => void changeCartQuantity(1)}>+</button>
        </div> : null}

        <p className={`${styles.message} ${message ? '' : styles.messageEmpty}`.trim()} role="status" aria-live="polite" aria-hidden={!message}>
          {message || '\u00a0'}
        </p>
      </div>
    </article>
  );
}
