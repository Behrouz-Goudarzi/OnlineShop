import { useEffect, useMemo, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { errorMessage } from '../api/errors';
import { addComment } from '../api/resources/comments/actions/addComment';
import { listComments } from '../api/resources/comments/actions/listComments';
import { getProduct } from '../api/resources/catalog/actions/getProduct';
import type { ProductQuantityPolicy } from '../api/types';
import { AdBanner } from '../components/ui/AdBanner';
import { ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Price } from '../components/ui/Price';
import { Seo } from '../components/ui/Seo';
import { useAuth } from '../auth/AuthProvider';
import { useAsync } from '../hooks/useAsync';
import { useCart } from '../state/CartProvider';
import { useCompare } from '../state/CompareProvider';
import { useWishlist } from '../state/WishlistProvider';

const eachPolicy: ProductQuantityPolicy = { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 99 };

export function ProductDetailsPage() {
  const { productId = '' } = useParams();
  const product = useAsync((signal) => getProduct(productId, signal), [productId]);
  const comments = useAsync((signal) => listComments(productId, signal), [productId]);
  const { isAuthenticated } = useAuth();
  const cart = useCart();
  const wishlist = useWishlist();
  const compare = useCompare();

  const policy = product.data?.quantityPolicy ?? eachPolicy;
  const [quantity, setQuantity] = useState(policy.minimumQuantity);
  const [message, setMessage] = useState<string | null>(null);
  const [commentText, setCommentText] = useState('');
  const [commentError, setCommentError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  // A weighted product starts at its minimum quantity (for example 250 grams), not at 1.
  useEffect(() => {
    if (product.data) setQuantity(product.data.quantityPolicy?.minimumQuantity ?? 1);
  }, [product.data]);

  const jsonLd = useMemo(() => {
    if (!product.data) return null;
    const data = product.data;
    return {
      '@context': 'https://schema.org',
      '@type': 'Product',
      name: data.name,
      description: data.description,
      sku: data.id,
      image: data.imageUrl ? [data.imageUrl] : [],
      offers: {
        '@type': 'Offer',
        price: data.price,
        priceCurrency: data.currency === 'TOM' ? 'IRR' : data.currency,
        availability: data.available ? 'https://schema.org/InStock' : 'https://schema.org/OutOfStock',
        url: window.location.href
      }
    };
  }, [product.data]);

  if (product.loading) return <PageSkeleton rows={4} />;
  if (product.error) return <ErrorState message={product.error} onRetry={product.reload} />;
  if (!product.data) return null;

  const data = product.data;
  const step = Math.max(1, policy.step);
  const max = Math.max(policy.minimumQuantity, policy.maximumQuantity);

  async function handleAdd() {
    setMessage(null);
    const ok = await cart.add(data, quantity);
    if (ok) setMessage('به سبد خرید اضافه شد.');
  }

  async function handleComment() {
    if (!commentText.trim()) return;
    setSubmitting(true);
    setCommentError(null);
    try {
      await addComment(data.id, commentText.trim());
      setCommentText('');
      comments.reload();
    } catch (failure) {
      setCommentError(errorMessage(failure));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <>
      <Seo
        title={`${data.name} | فروشگاه`}
        description={data.description}
        image={data.imageUrl || null}
        type="product"
        jsonLd={jsonLd}
      />
      <nav className="breadcrumbs" aria-label="مسیر">
        <Link to="/search">فروشگاه</Link>
        <span aria-hidden="true">/</span>
        <span>{data.name}</span>
      </nav>

      <div className="product-detail">
        <div className="product-detail-media">
          {data.imageUrl ? (
            <img src={data.imageUrl} alt={data.name} loading="eager" decoding="async" width={640} height={480} />
          ) : (
            <span className="product-media-fallback" aria-hidden="true">🌾</span>
          )}
        </div>
        <div className="product-detail-info">
          <p className="eyebrow">خوبی‌های هر روز</p>
          <h1>{data.name}</h1>
          <p>{data.description}</p>
          <p className="muted">{data.unit} · {data.available ? 'موجود' : 'ناموجود'}</p>
          <Price amount={data.price} original={data.originalPrice} currency={data.currency} />

          <div className="quantity-row">
            <label htmlFor="quantity">مقدار</label>
            <input
              id="quantity"
              type="number"
              min={policy.minimumQuantity}
              max={max}
              step={step}
              value={quantity}
              onChange={(event) => setQuantity(Number(event.target.value))}
            />
            <span className="muted">{policy.byWeight ? 'گرم' : data.unit}</span>
          </div>

          <div className="product-detail-actions">
            <button type="button" className="button button-primary" disabled={!data.available || cart.busy} onClick={handleAdd}>
              افزودن به سبد
            </button>
            <button
              type="button"
              className={`button button-secondary ${wishlist.has(data.id) ? 'is-active' : ''}`}
              onClick={() => void wishlist.toggle(data.id).catch((failure: unknown) => setMessage(errorMessage(failure)))}
            >
              {wishlist.has(data.id) ? 'ذخیره شده' : 'ذخیره محصول'}
            </button>
            <button type="button" className="button button-secondary" onClick={() => compare.toggle(data.id)}>
              {compare.has(data.id) ? 'در مقایسه' : 'افزودن به مقایسه'}
            </button>
          </div>
          {message ? <p className="inline-note" role="status">{message}</p> : null}
          {cart.error ? <p className="inline-error" role="alert">{cart.error}</p> : null}
        </div>
      </div>

      <AdBanner placement={2} productId={data.id} />

      <section className="section">
        <h2>نظر خریداران</h2>
        {comments.loading ? <PageSkeleton rows={2} /> : null}
        {comments.data && comments.data.length === 0 ? <p className="muted">هنوز نظری ثبت نشده است.</p> : null}
        <ul className="comment-list">
          {(comments.data ?? []).map((comment) => (
            <li key={comment.id} className="comment">
              <strong>{comment.displayName}</strong>
              <p>{comment.text}</p>
            </li>
          ))}
        </ul>

        {isAuthenticated ? (
          <div className="comment-form">
            <label htmlFor="comment">نظر شما</label>
            <textarea id="comment" rows={3} value={commentText} onChange={(event) => setCommentText(event.target.value)} />
            {commentError ? <p className="inline-error" role="alert">{commentError}</p> : null}
            <button type="button" className="button button-primary" disabled={submitting || !commentText.trim()} onClick={handleComment}>
              {submitting ? 'در حال ارسال…' : 'ثبت نظر'}
            </button>
          </div>
        ) : (
          <p className="muted">
            برای ثبت نظر <Link className="text-link" to="/login">وارد حساب خود شوید</Link>.
          </p>
        )}
      </section>
    </>
  );
}
