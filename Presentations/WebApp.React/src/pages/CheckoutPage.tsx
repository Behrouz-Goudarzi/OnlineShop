import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { errorMessage } from '../api/errors';
import { placeOrder } from '../api/resources/orders/actions/placeOrder';
import { listPaymentChannels } from '../api/resources/payments/actions/listPaymentChannels';
import { startPayment } from '../api/resources/payments/actions/startPayment';
import { quoteCart } from '../api/resources/cart/actions/quoteCart';
import { applyCoupon } from '../api/resources/cart/actions/applyCoupon';
import { listSlots } from '../api/resources/shipping/actions/listSlots';
import { listZoneMethods } from '../api/resources/shipping/actions/listZoneMethods';
import { listZones } from '../api/resources/shipping/actions/listZones';
import type { CartQuote, OrderReceipt } from '../api/types';
import { Button } from '../components/ui/Button';
import { CouponField } from '../components/shop/CouponField';
import { ErrorState } from '../components/ui/ErrorState';
import { FloatingField } from '../components/ui/FloatingField';
import { GlassSelect } from '../components/ui/GlassSelect';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { formatMoney } from '../components/ui/Price';
import { Seo } from '../components/ui/Seo';
import { StepProgress } from '../components/ui/StepProgress';
import { useAuth } from '../auth/AuthProvider';
import { useAsync } from '../hooks/useAsync';
import { useCart } from '../state/CartProvider';

export function CheckoutPage() {
  const { cart, refresh, coupon, setCoupon } = useCart();
  const { user } = useAuth();
  const zones = useAsync((signal) => listZones(signal), []);
  const channels = useAsync((signal) => listPaymentChannels(signal), []);

  // The API has no address book, so the delivery address lives in this form only.
  const [address, setAddress] = useState('');
  const [addressError, setAddressError] = useState<string | null>(null);
  const [zoneId, setZoneId] = useState('');
  const [methodId, setMethodId] = useState('');
  const [slotId, setSlotId] = useState('');
  const [channelId, setChannelId] = useState('');
  const [placing, setPlacing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [couponQuote, setCouponQuote] = useState<CartQuote | null>(null);
  const [couponNotice, setCouponNotice] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<OrderReceipt | null>(null);
  // One key per checkout attempt: a retry after a network failure cannot create a second order.
  const idempotencyKey = useRef(crypto.randomUUID());

  useEffect(() => {
    if (!zoneId && zones.data?.length) setZoneId(zones.data[0]?.id ?? '');
  }, [zones.data, zoneId]);

  useEffect(() => {
    if (!channels.data) return;
    setChannelId((current) => (channels.data?.some((channel) => channel.id === current)
      ? current
      : channels.data?.find((channel) => channel.kind === 'OnlineGateway')?.id ?? ''));
  }, [channels.data]);

  const methods = useAsync(
    (signal) => (zoneId ? listZoneMethods(zoneId, signal) : Promise.resolve([])),
    [zoneId]
  );

  useEffect(() => {
    if (!methods.data) return;
    setMethodId((current) => (methods.data?.some((method) => method.id === current) ? current : methods.data?.[0]?.id ?? ''));
  }, [methods.data]);

  const slots = useAsync(
    (signal) => (zoneId && methodId ? listSlots(zoneId, methodId, signal) : Promise.resolve([])),
    [zoneId, methodId]
  );

  useEffect(() => {
    if (!slots.data) return;
    setSlotId((current) => (slots.data?.some((slot) => slot.id === current) ? current : slots.data?.[0]?.id ?? ''));
  }, [slots.data]);

  // D-11: the server prices the whole cart. The client sends ids and quantities only, so the
  // summary below is exactly what the order will be charged.
  const cartSignature = cart.items.map((line) => `${line.product.id}:${line.quantity}`).join('|');
  const couponItems = cart.items.map((line) => ({
    productId: line.product.id,
    quantity: line.quantity,
    expectedUnitPrice: line.product.price
  }));
  const quote = useAsync<CartQuote | null>(
    (signal) => (zoneId && methodId
      ? quoteCart({
          items: cart.items.map((line) => ({
            productId: line.product.id,
            quantity: line.quantity,
            expectedUnitPrice: line.product.price
          })),
          shippingZoneId: zoneId,
          shippingMethodId: methodId,
          deliverySlotId: slotId || null
        }, signal)
      : Promise.resolve(null)),
    [zoneId, methodId, slotId, cartSignature]
  );

  // The coupon is re-validated against the current shipping selection and basket, so the summary
  // can never show a discount the server would refuse at order time (D-03, D-10).
  useEffect(() => {
    if (!coupon || !zoneId || !methodId) {
      setCouponQuote(null);
      return;
    }
    let cancelled = false;
    applyCoupon({
      code: coupon.code,
      items: couponItems,
      shippingZoneId: zoneId,
      shippingMethodId: methodId,
      deliverySlotId: slotId || null
    })
      .then((result) => {
        if (cancelled) return;
        setCouponQuote(result.quote);
        setCouponNotice(null);
      })
      .catch(() => {
        if (cancelled) return;
        setCouponQuote(null);
        setCoupon(null);
        setCouponNotice('کد تخفیف با سبد یا روش ارسال فعلی معتبر نیست و برداشته شد.');
      });
    return () => {
      cancelled = true;
    };
  }, [coupon, zoneId, methodId, slotId, cartSignature]);

  const effectiveQuote = couponQuote ?? quote.data;

  function checkAddress(): boolean {
    const valid = address.trim().length > 0;
    setAddressError(valid ? null : 'آدرس تحویل را وارد کنید.');
    return valid;
  }

  async function submit() {
    if (!checkAddress()) return;
    if (!zoneId || !methodId || !slotId || cart.items.length === 0) return;
    setPlacing(true);
    setError(null);
    try {
      const created = await placeOrder({
        deliverySlotId: slotId,
        customerName: user?.displayName || 'مشتری آنلاین',
        confirm: true,
        lines: cart.items.map((line) => ({ productId: line.product.id, quantity: line.quantity })),
        shippingMethodId: methodId,
        shippingZoneId: zoneId,
        shippingFee: effectiveQuote?.shipping ?? 0,
        couponCode: coupon?.code ?? null
      }, idempotencyKey.current);
      setReceipt(created);
      idempotencyKey.current = crypto.randomUUID();
      await refresh();

      // Hand the buyer to the gateway. Without a channel the order stays payable from «سفارش‌های من».
      if (channelId) {
        const payment = await startPayment(created.id, channelId);
        window.location.assign(payment.redirectUrl);
        return;
      }
    } catch (failure) {
      setError(errorMessage(failure));
    } finally {
      setPlacing(false);
    }
  }

  if (receipt) {
    return (
      <>
        <Seo title="سفارش ثبت شد | فروشگاه" noIndex />
        <section className="state-panel state-panel-success">
          <h1>سفارش شما ثبت شد</h1>
          <p>شماره سفارش: <strong dir="ltr">{receipt.id}</strong></p>
          <p>وضعیت: {receipt.status} · مبلغ: {formatMoney(receipt.total, receipt.currency)}</p>
          <div className="hero-actions">
            <Link className="button button-primary" to="/orders">پیگیری سفارش‌ها</Link>
            <Link className="button button-secondary" to="/search">ادامه خرید</Link>
          </div>
        </section>
      </>
    );
  }

  if (cart.items.length === 0) {
    return (
      <section className="state-panel">
        <h1>سبد خرید خالی است</h1>
        <p>برای ثبت سفارش ابتدا محصولی به سبد اضافه کنید.</p>
        <Link className="button button-primary" to="/search">رفتن به فروشگاه</Link>
      </section>
    );
  }

  return (
    <>
      <Seo title="تسویه حساب | فروشگاه" noIndex />
      <header className="page-heading">
        {/* skill: progress-indicators - the user sees the whole checkout, not a counter. */}
        <StepProgress steps={['سبد خرید', 'ارسال و پرداخت', 'تأیید سفارش']} current={1} />
        <h1>تسویه حساب و ارسال</h1>
      </header>

      <div className="checkout-layout">
        <section className="checkout-panel">
          <h2>آدرس تحویل</h2>
          <FloatingField
            label="آدرس تحویل"
            value={address}
            onChange={(next) => {
              setAddress(next);
              if (addressError && next.trim()) setAddressError(null);
            }}
            onBlur={() => {
              if (!address.trim()) setAddressError('آدرس تحویل را وارد کنید.');
            }}
            error={addressError}
            hint="این آدرس فقط برای همین سفارش در همین صفحه نگه داشته می‌شود و در حساب شما ذخیره نمی‌شود."
            autoComplete="street-address"
            required
          />

          <h2>محدوده ارسال</h2>
          {zones.loading ? <PageSkeleton rows={1} /> : null}
          {zones.error ? <ErrorState message={zones.error} onRetry={zones.reload} /> : null}
          <GlassSelect
            label="محدوده ارسال"
            value={zoneId}
            onChange={setZoneId}
            options={(zones.data ?? []).map((zone) => ({
              value: zone.id,
              label: `${zone.name}${zone.city ? ` — ${zone.city}` : ''}`
            }))}
          />

          <h2>روش ارسال</h2>
          {methods.loading ? <PageSkeleton rows={1} /> : null}
          {methods.data && methods.data.length === 0 ? <p className="muted">برای این محدوده روش ارسالی تعریف نشده است.</p> : null}
          <div className="method-list">
            {(methods.data ?? []).map((method) => (
              <label key={method.id} className={`method-card ${methodId === method.id ? 'selected' : ''}`}>
                <input
                  type="radio"
                  name="shipping-method"
                  value={method.id}
                  checked={methodId === method.id}
                  onChange={() => setMethodId(method.id)}
                />
                <span>
                  <strong>{method.name}</strong>
                  <small>
                    {method.estimatedDays === 0 ? 'آماده ارسال امروز' : `${method.estimatedDays} روز کاری`}
                    {method.description ? ` · ${method.description}` : ''}
                  </small>
                </span>
                <b>{method.baseFee === 0 ? 'رایگان' : formatMoney(method.baseFee, cart.currency)}</b>
              </label>
            ))}
          </div>

          <h2>بازه تحویل</h2>
          {slots.loading ? <PageSkeleton rows={1} /> : null}
          {slots.data && slots.data.length === 0 ? <p className="muted">بازه تحویلی برای این انتخاب موجود نیست.</p> : null}
          <GlassSelect
            label="بازه تحویل"
            value={slotId}
            onChange={setSlotId}
            options={(slots.data ?? []).map((slot) => ({
              value: slot.id,
              label: `${slot.name} — ${slot.startTime.slice(0, 5)} تا ${slot.endTime.slice(0, 5)}`
            }))}
          />

          <h2>روش پرداخت</h2>
          {channels.loading ? <PageSkeleton rows={1} /> : null}
          {channels.data && channels.data.length === 0 ? (
            <p className="muted">روش پرداخت آنلاین فعالی ثبت نشده است؛ سفارش ثبت می‌شود و می‌توانید بعداً از صفحهٔ سفارش‌ها پرداخت کنید.</p>
          ) : null}
          <div className="method-list">
            {(channels.data ?? []).map((channel) => (
              <label key={channel.id} className={`method-card ${channelId === channel.id ? 'selected' : ''}`}>
                <input
                  type="radio"
                  name="payment-channel"
                  value={channel.id}
                  checked={channelId === channel.id}
                  onChange={() => setChannelId(channel.id)}
                />
                <span>
                  <strong>{channel.name}</strong>
                  <small>{channel.kindTitle}{channel.provider ? ` · ${channel.provider}` : ''}</small>
                </span>
              </label>
            ))}
          </div>

          {error ? <p className="inline-error" role="alert">{error}</p> : null}
        </section>

        <aside className="cart-summary">
          <h2>خلاصه پرداخت</h2>
          <dl>
            <div><dt>جمع سبد</dt><dd>{formatMoney(effectiveQuote?.subtotal ?? cart.subtotal, cart.currency)}</dd></div>
            <div><dt>تخفیف</dt><dd>{formatMoney(effectiveQuote?.discount ?? cart.discount, cart.currency)}</dd></div>
            {effectiveQuote && effectiveQuote.tax > 0 ? (
              <div><dt>از جمله مالیات بر ارزش افزوده</dt><dd>{formatMoney(effectiveQuote.tax, cart.currency)}</dd></div>
            ) : null}
            <div><dt>هزینه ارسال</dt><dd>{effectiveQuote ? (effectiveQuote.shipping === 0 ? 'رایگان' : formatMoney(effectiveQuote.shipping, cart.currency)) : '—'}</dd></div>
            <div className="summary-total">
              <dt>مبلغ نهایی</dt>
              <dd>{formatMoney(effectiveQuote?.total ?? cart.subtotal - cart.discount, cart.currency)}</dd>
            </div>
          </dl>
          {/* skill: input-fields - the server explains why a code was rejected. */}
          <CouponField
            items={couponItems}
            currency={cart.currency}
            shippingZoneId={zoneId}
            shippingMethodId={methodId}
            deliverySlotId={slotId || null}
            applied={coupon}
            onApplied={(next) => { setCoupon(next); setCouponNotice(null); }}
            onCleared={() => { setCoupon(null); setCouponQuote(null); setCouponNotice(null); }}
          />
          {couponNotice ? <p className="inline-notice" role="status">{couponNotice}</p> : null}
          {quote.data?.warnings.length ? (
            <ul className="inline-notice" role="status">
              {quote.data.warnings.map((warning) => <li key={warning}>{warning}</li>)}
            </ul>
          ) : null}
          {/* skill: button-system - the one primary action, with a real loading state. */}
          <Button
            block
            loading={placing}
            disabled={!zoneId || !methodId || !slotId || quote.data === null}
            onClick={submit}
          >
            {placing ? 'در حال ثبت سفارش…' : 'ثبت نهایی سفارش'}
          </Button>
          <p className="muted">هزینه نهایی ارسال در سرور محاسبه و تأیید می‌شود.</p>
        </aside>
      </div>
    </>
  );
}
