import { Link } from 'react-router-dom';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Price, formatMoney } from '../components/ui/Price';
import { Seo } from '../components/ui/Seo';
import { useAuth } from '../auth/AuthProvider';
import { useCart } from '../state/CartProvider';

export function CartPage() {
  const { cart, busy, error, setQuantity, remove, refresh } = useCart();
  const { isAuthenticated } = useAuth();

  if (busy && cart.items.length === 0) return <PageSkeleton rows={3} />;

  return (
    <>
      <Seo title="سبد خرید | فروشگاه" description="بازبینی سبد خرید و ادامه فرآیند پرداخت." noIndex />
      <header className="page-heading">
        <p className="eyebrow">مرحله ۱ از ۳</p>
        <h1>سبد خرید</h1>
      </header>

      {error ? <ErrorState message={error} onRetry={() => void refresh()} /> : null}
      {cart.items.length === 0 ? (
        <EmptyState title="سبد خرید شما خالی است." description="از فروشگاه محصولی انتخاب کنید." />
      ) : (
        <div className="cart-layout">
          <ul className="cart-lines">
            {cart.items.map((line) => (
              <li key={line.id} className="cart-line">
                {line.product.imageUrl ? (
                  <img src={line.product.imageUrl} alt={line.product.name} loading="lazy" decoding="async" width={80} height={80} />
                ) : (
                  <span className="product-media-fallback" aria-hidden="true">🌾</span>
                )}
                <div className="cart-line-body">
                  <Link to={`/products/${encodeURIComponent(line.product.id)}`}>{line.product.name}</Link>
                  <small>{line.product.unit}</small>
                  <Price amount={line.lineTotal} currency={cart.currency} />
                  {line.discount > 0 ? <small className="discount-note">تخفیف {formatMoney(line.discount, cart.currency)}</small> : null}
                </div>
                <div className="cart-line-actions">
                  <div className="stepper">
                    <button type="button" aria-label="کاهش" disabled={busy} onClick={() => void setQuantity(line.id, line.quantity - 1)}>−</button>
                    <span>{line.quantity}</span>
                    <button type="button" aria-label="افزایش" disabled={busy} onClick={() => void setQuantity(line.id, line.quantity + 1)}>+</button>
                  </div>
                  <button type="button" className="text-button" disabled={busy} onClick={() => void remove(line.id)}>حذف</button>
                </div>
              </li>
            ))}
          </ul>

          <aside className="cart-summary">
            <h2>خلاصه سفارش</h2>
            <dl>
              <div><dt>جمع کالاها</dt><dd>{formatMoney(cart.subtotal, cart.currency)}</dd></div>
              <div><dt>تخفیف</dt><dd>{formatMoney(cart.discount, cart.currency)}</dd></div>
              <div className="summary-total"><dt>مبلغ قابل پرداخت</dt><dd>{formatMoney(cart.subtotal - cart.discount, cart.currency)}</dd></div>
            </dl>
            <p className="muted">هزینه ارسال در مرحله بعد و بر اساس منطقه و روش ارسال محاسبه می‌شود.</p>
            {isAuthenticated ? (
              <Link className="button button-primary full-width" to="/checkout">ادامه و انتخاب ارسال</Link>
            ) : (
              <Link className="button button-primary full-width" to="/login" state={{ from: '/checkout' }}>ورود و ادامه خرید</Link>
            )}
          </aside>
        </div>
      )}
    </>
  );
}
