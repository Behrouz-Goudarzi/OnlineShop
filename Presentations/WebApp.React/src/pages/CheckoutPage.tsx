import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { errorMessage } from '../api/errors';
import { listAddresses } from '../api/resources/addresses/actions/listAddresses';
import { placeOrder } from '../api/resources/orders/actions/placeOrder';
import { listPaymentChannels } from '../api/resources/payments/actions/listPaymentChannels';
import { startPayment } from '../api/resources/payments/actions/startPayment';
import { getQuote } from '../api/resources/shipping/actions/getQuote';
import { listSlots } from '../api/resources/shipping/actions/listSlots';
import { listZoneMethods } from '../api/resources/shipping/actions/listZoneMethods';
import { listZones } from '../api/resources/shipping/actions/listZones';
import type { OrderReceipt, ShippingQuote } from '../api/types';
import { Button } from '../components/ui/Button';
import { ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { formatMoney } from '../components/ui/Price';
import { Seo } from '../components/ui/Seo';
import { StepProgress } from '../components/ui/StepProgress';
import { useAuth } from '../auth/AuthProvider';
import { useAsync } from '../hooks/useAsync';
import { useCart } from '../state/CartProvider';

export function CheckoutPage() {
  const { cart, refresh } = useCart();
  const { user } = useAuth();
  const addresses = useAsync((signal) => listAddresses(signal), []);
  const zones = useAsync((signal) => listZones(signal), []);
  const channels = useAsync((signal) => listPaymentChannels(signal), []);

  const [addressId, setAddressId] = useState('');
  const [zoneId, setZoneId] = useState('');
  const [methodId, setMethodId] = useState('');
  const [slotId, setSlotId] = useState('');
  const [channelId, setChannelId] = useState('');
  const [placing, setPlacing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<OrderReceipt | null>(null);
  // One key per checkout attempt: a retry after a network failure cannot create a second order.
  const idempotencyKey = useRef(crypto.randomUUID());

  useEffect(() => {
    if (!addressId && addresses.data?.length) setAddressId(addresses.data[0]?.id ?? '');
  }, [addresses.data, addressId]);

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

  const quote = useAsync<ShippingQuote | null>(
    (signal) => (zoneId && methodId
      ? getQuote({ subtotal: cart.subtotal, zoneId, methodId, deliverySlotId: slotId || null }, signal)
      : Promise.resolve(null)),
    [zoneId, methodId, slotId, cart.subtotal]
  );

  async function submit() {
    if (!zoneId || !methodId || !slotId || cart.items.length === 0) return;
    setPlacing(true);
    setError(null);
    try {
      const created = await placeOrder({
        addressId,
        deliverySlotId: slotId,
        customerName: user?.displayName || 'مشتری آنلاین',
        confirm: true,
        lines: cart.items.map((line) => ({ productId: line.product.id, quantity: line.quantity })),
        shippingMethodId: methodId,
        shippingZoneId: zoneId,
        shippingFee: quote.data?.fee ?? 0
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
          {addresses.loading ? <PageSkeleton rows={1} /> : null}
          {addresses.error ? <ErrorState message={addresses.error} onRetry={addresses.reload} /> : null}
          {addresses.data && addresses.data.length > 0 ? (
            <select value={addressId} onChange={(event) => setAddressId(event.target.value)} aria-label="آدرس تحویل">
              {addresses.data.map((address) => (
                <option key={address.id} value={address.id}>{address.label} — {address.summary}</option>
              ))}
            </select>
          ) : (
            <p className="muted">آدرس ذخیره‌شده‌ای ندارید؛ سفارش با اطلاعات تماس حساب شما ثبت می‌شود.</p>
          )}

          <h2>محدوده ارسال</h2>
          {zones.loading ? <PageSkeleton rows={1} /> : null}
          {zones.error ? <ErrorState message={zones.error} onRetry={zones.reload} /> : null}
          <select value={zoneId} onChange={(event) => setZoneId(event.target.value)} aria-label="محدوده ارسال">
            {(zones.data ?? []).map((zone) => (
              <option key={zone.id} value={zone.id}>{zone.name}{zone.city ? ` — ${zone.city}` : ''}</option>
            ))}
          </select>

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
          <select value={slotId} onChange={(event) => setSlotId(event.target.value)} aria-label="بازه تحویل">
            {(slots.data ?? []).map((slot) => (
              <option key={slot.id} value={slot.id}>{slot.name} — {slot.startTime.slice(0, 5)} تا {slot.endTime.slice(0, 5)}</option>
            ))}
          </select>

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
            <div><dt>جمع سبد</dt><dd>{formatMoney(cart.subtotal, cart.currency)}</dd></div>
            <div><dt>تخفیف</dt><dd>{formatMoney(cart.discount, cart.currency)}</dd></div>
            <div><dt>هزینه ارسال</dt><dd>{quote.data ? (quote.data.fee === 0 ? 'رایگان' : formatMoney(quote.data.fee, cart.currency)) : '—'}</dd></div>
            <div className="summary-total">
              <dt>مبلغ نهایی</dt>
              <dd>{formatMoney(cart.subtotal - cart.discount + (quote.data?.fee ?? 0), cart.currency)}</dd>
            </div>
          </dl>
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
