import { useState } from 'react';
import { Link } from 'react-router-dom';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Price, formatMoney } from '../components/ui/Price';
import { Seo } from '../components/ui/Seo';
import { StepProgress } from '../components/ui/StepProgress';
import { QuantityPicker } from '../components/ui/QuantityPicker';
import { CouponField } from '../components/shop/CouponField';
import { FreeShippingProgress } from '../components/shop/sales/FreeShippingProgress';
import { useAuth } from '../auth/AuthProvider';
import { useCart } from '../state/CartProvider';
import { Icon } from '../icons/Icon';
import { formatNumber, formatQuantity, type QuantityPolicy } from '../lib/quantity';
import { mediaUrl } from '../lib/site';
import type { CartQuote } from '../api/types';

const eachPolicy: QuantityPolicy = { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 999 };

export function CartPage() {
  const { cart, busy, error, setQuantity, remove, refresh, coupon, setCoupon } = useCart();
  const { isAuthenticated } = useAuth();
  // The coupon lives in the cart context; this only keeps the re-priced snapshot it returned.
  const [couponQuote, setCouponQuote] = useState<CartQuote | null>(null);

  const couponItems = cart.items.map((line) => ({
    productId: line.product.id,
    quantity: line.quantity,
    expectedUnitPrice: line.product.price
  }));
  // A stale quote from a previous basket must never be shown as the payable amount.
  const liveQuote = coupon && couponQuote ? couponQuote : null;
  const payable = liveQuote ? liveQuote.total : cart.subtotal - cart.discount;

  if (busy && cart.items.length === 0) return <PageSkeleton rows={3} />;

  return (
    <>
      <Seo title="سبد خرید | فروشگاه" description="بازبینی سبد خرید و ادامه فرآیند پرداخت." noIndex />
      <header className="page-heading">
        {/* skill: progress-indicators - named checkout steps instead of a bare "1 of 3". */}
        <StepProgress steps={['سبد خرید', 'ارسال و پرداخت', 'تأیید سفارش']} current={0} />
        <h1>سبد خرید</h1>
      </header>

      {error ? <ErrorState message={error} onRetry={() => void refresh()} /> : null}
      {cart.items.length === 0 ? (
        <EmptyState title="سبد خرید شما خالی است." description="از فروشگاه محصولی انتخاب کنید." />
      ) : (
        <div className="cart-layout">
          <ul className="cart-lines">
            {cart.items.map((line) => {
              const policy = line.product.quantityPolicy ?? eachPolicy;
              const stockMaximum = typeof line.product.stockQuantity === 'number'
                ? Math.floor(line.product.stockQuantity)
                : policy.maximumQuantity;
              const boundedPolicy: QuantityPolicy = {
                ...policy,
                maximumQuantity: Math.max(policy.minimumQuantity, Math.min(policy.maximumQuantity, stockMaximum)),
              };

              return (
                <li key={line.id} className="cart-line">
                  {line.product.imageUrl ? (
                    <img src={mediaUrl(line.product.imageUrl)} alt={line.product.name} loading="lazy" decoding="async" width={80} height={80} />
                  ) : (
                    <span className="product-media-fallback" aria-hidden="true"><Icon name="Wheat" size={20} /></span>
                  )}
                  <div className="cart-line-body">
                    <Link to={`/products/${encodeURIComponent(line.product.id)}`}>{line.product.name}</Link>
                    <small>{formatQuantity(line.quantity, line.product.quantityPolicy, line.product.unit)}</small>
                    {line.product.quantityPolicy?.byWeight && line.product.price ? (
                      <small className="muted">هر کیلوگرم {formatNumber(line.product.price)} {cart.currency === 'TOM' ? 'تومان' : cart.currency}</small>
                    ) : null}
                    <Price amount={line.lineTotal} currency={cart.currency} />
                    {line.discount > 0 ? <small className="discount-note">تخفیف {formatMoney(line.discount, cart.currency)}</small> : null}
                  </div>
                  <div className="cart-line-actions">
                    {/* skill: input-fields - 48px quantity stepper with an automatic gram/kilogram label. */}
                    <QuantityPicker
                      value={line.quantity}
                      onChange={(next) => void setQuantity(line.id, next)}
                      policy={boundedPolicy}
                      unitTitle={line.product.unit}
                      busy={busy}
                      label={`مقدار ${line.product.name}`}
                    />
                    <button
                      type="button"
                      className="icon-button neu-btn cart-remove"
                      aria-label={`حذف ${line.product.name} از سبد خرید`}
                      title="حذف از سبد خرید"
                      disabled={busy}
                      onClick={() => void remove(line.id)}
                    >
                      <Icon name="Close" size={20} />
                    </button>
                  </div>
                </li>
              );
            })}
          </ul>

          <aside className="cart-summary">
            <h2>خلاصه سفارش</h2>
            <dl>
              <div><dt>جمع کالاها</dt><dd>{formatMoney(cart.subtotal, cart.currency)}</dd></div>
              <div><dt>تخفیف</dt><dd>{formatMoney(cart.discount + (liveQuote ? coupon!.discount : 0), cart.currency)}</dd></div>
              <div className="summary-total"><dt>مبلغ قابل پرداخت</dt><dd>{formatMoney(payable, cart.currency)}</dd></div>
            </dl>
            {/* skill: input-fields - the server returns the reason when a code is rejected. */}
            <CouponField
              items={couponItems}
              currency={cart.currency}
              applied={coupon}
              onApplied={(next, quote) => { setCoupon(next); setCouponQuote(quote); }}
              onCleared={() => { setCoupon(null); setCouponQuote(null); }}
            />
            {/* skill: sales-boosters - renders only when a free-shipping threshold is configured. */}
            <FreeShippingProgress subtotal={cart.subtotal} currency={cart.currency} />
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
