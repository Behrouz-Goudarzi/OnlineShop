import { useState } from 'react';
import { Link } from 'react-router-dom';
import { errorMessage } from '../../api/errors';
import type { Product } from '../../api/types';
import { useCart } from '../../state/CartProvider';
import { useCompare } from '../../state/CompareProvider';
import { useWishlist } from '../../state/WishlistProvider';
import { Price } from '../ui/Price';

export function ProductCard({ product }: { product: Product }) {
  const { add, busy } = useCart();
  const wishlist = useWishlist();
  const compare = useCompare();
  const [message, setMessage] = useState<string | null>(null);

  const saved = wishlist.has(product.id);
  const comparing = compare.has(product.id);

  async function handleAdd() {
    setMessage(null);
    const ok = await add(product);
    if (ok) setMessage('به سبد خرید اضافه شد.');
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
        <small className="product-unit">{product.unit}</small>
        <Price amount={product.price} original={product.originalPrice} currency={product.currency} />
        <div className="product-actions">
          <button type="button" className="button button-primary" disabled={!product.available || busy} onClick={handleAdd}>
            افزودن به سبد
          </button>
          <button
            type="button"
            className={`icon-button ${saved ? 'is-active' : ''}`}
            aria-pressed={saved}
            aria-label={saved ? 'حذف از ذخیره‌شده‌ها' : 'ذخیره محصول'}
            onClick={handleWishlist}
          >
            {saved ? '❤️' : '🤍'}
          </button>
          <button
            type="button"
            className={`icon-button ${comparing ? 'is-active' : ''}`}
            aria-pressed={comparing}
            aria-label={comparing ? 'حذف از مقایسه' : 'افزودن به مقایسه'}
            onClick={() => compare.toggle(product.id)}
          >
            ⚖️
          </button>
        </div>
        {message ? <p className="product-message" role="status">{message}</p> : null}
      </div>
    </article>
  );
}
