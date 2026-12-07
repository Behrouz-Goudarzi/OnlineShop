import { useState } from 'react';
import { Link } from 'react-router-dom';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { formatMoney } from '../components/ui/Price';
import { Seo } from '../components/ui/Seo';
import { StepProgress } from '../components/ui/StepProgress';
import { CartLineRow } from '../components/shop/CartLineRow';
import { CouponField } from '../components/shop/CouponField';
import { FreeShippingProgress } from '../components/shop/sales/FreeShippingProgress';
import { useAuth } from '../auth/AuthProvider';
import { useCart } from '../state/CartProvider';
import type { CartQuote } from '../api/types';

export function CartPage() {
  const { cart, busy, error, refresh, coupon, setCoupon } = useCart();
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
        <>
          <EmptyState title="سبد خرید شما خالی است." description="از فروشگاه محصولی انتخاب کنید." />
          <Link className="button button-primary" to="/search">ادامه خرید</Link>
        </>
      ) : (
        <div className="cart-layout">
          <ul className="cart-lines">
            {cart.items.map((line) => <CartLineRow key={line.id} line={line} />)}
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
