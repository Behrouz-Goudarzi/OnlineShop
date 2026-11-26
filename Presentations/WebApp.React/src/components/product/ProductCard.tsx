import { useState } from 'react';
import { Link } from 'react-router-dom';
import { errorMessage } from '../../api/errors';
import type { Product } from '../../api/types';
import { useCart } from '../../state/CartProvider';
import { useCompare } from '../../state/CompareProvider';
import { useWishlist } from '../../state/WishlistProvider';
import { Button } from '../ui/Button';
import { Price } from '../ui/Price';
import { formatQuantity } from '../../lib/quantity';

// skill: card-layout-system + button-system
// 24px padding, 8px inner gaps, one loud element (the price), a 1px border with a 4px /
// 200ms hover lift, and exactly one full-width 48px primary action per card.
export function ProductCard({ product }: { product: Product }) {
  const { add, busy } = useCart();
  const wishlist = useWishlist();
  const compare = useCompare();
  const [message, setMessage] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);

  const saved = wishlist.has(product.id);
  const comparing = compare.has(product.id);
  // The quick add uses the minimum the admin configured: 100 grams for weight, one piece otherwise.
  const quickAddQuantity = product.quantityPolicy?.byWeight ? product.quantityPolicy.minimumQuantity : 1;

  async function handleAdd() {
    setMessage(null);
    setAdding(true);
    try {
      const ok = await add(product, quickAddQuantity);
      if (ok) setMessage(`${formatQuantity(quickAddQuantity, product.quantityPolicy, product.unit)} به سبد خرید اضافه شد.`);
    } finally {
      setAdding(false);
    }
  }

  async function handleWishlist() {
    setMessage(null);
    try {
      await wishlist.toggle(product.id);
    } catch (failure) {
      setMessage(errorMessage(failure));
    }
  }

  return (
    <article className="product-card">
      <Link to={`/products/${encodeURIComponent(product.id)}`} className="product-media">
        {product.imageUrl ? (
          <img src={product.imageUrl} alt={product.name} loading="lazy" decoding="async" width={320} height={240} />
        ) : (
          <span className="product-media-fallback" aria-hidden="true">🌾</span>
        )}
        {product.badge ? <span className="product-badge">{product.badge}</span> : null}
        {!product.available ? <span className="product-badge product-badge-muted">ناموجود</span> : null}
      </Link>

      <div className="product-body">
        <Link to={`/products/${encodeURIComponent(product.id)}`} className="product-title">
          {product.name}
        </Link>
        <small className="product-unit">
          {product.quantityPolicy?.byWeight ? 'قیمت هر کیلوگرم' : product.unit}
        </small>
        <Price amount={product.price} original={product.originalPrice} currency={product.currency} />
        <div className="product-actions">
          <Button
            icon="🛒"
            disabled={!product.available || busy}
            loading={adding}
            onClick={handleAdd}
          >
            افزودن به سبد
          </Button>
          <button
            type="button"
            className={`icon-button ${saved ? 'is-active' : ''}`}
            aria-pressed={saved}
            aria-label={saved ? 'حذف از ذخیره‌شده‌ها' : 'ذخیره محصول'}
            onClick={handleWishlist}
          >
            <span aria-hidden="true">{saved ? '❤️' : '🤍'}</span>
          </button>
          <button
            type="button"
            className={`icon-button ${comparing ? 'is-active' : ''}`}
            aria-pressed={comparing}
            aria-label={comparing ? 'حذف از مقایسه' : 'افزودن به مقایسه'}
            onClick={() => compare.toggle(product.id)}
          >
            <span aria-hidden="true">⚖️</span>
          </button>
        </div>
        {message ? <p className="product-message" role="status">{message}</p> : null}
      </div>
    </article>
  );
}
