// skill: onboarding / progress-indicators / input-fields / button-system
// §8 one-page checkout. The address book, the delivery promise and the price all come from the
// server: the page only chooses. A guest types an address and buys in the same call, and the
// summary stays in view so the amount being confirmed is never off screen.
import { useEffect, useMemo, useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { errorMessage, isApiError } from '../api/errors';
import { listAddresses } from '../api/resources/addresses/actions/listAddresses';
import { createAddress } from '../api/resources/addresses/actions/createAddress';
import { getCheckoutOptions } from '../api/resources/checkout/actions/getCheckoutOptions';
import { placeCheckoutOrder } from '../api/resources/checkout/actions/placeCheckoutOrder';
import { placeGuestOrder } from '../api/resources/checkout/actions/placeGuestOrder';
import { quoteCheckout } from '../api/resources/checkout/actions/quoteCheckout';
import { listShippingOptions } from '../api/resources/shipping/actions/listShippingOptions';
import { listPaymentChannels } from '../api/resources/payments/actions/listPaymentChannels';
import { startPayment } from '../api/resources/payments/actions/startPayment';
import { applyCoupon } from '../api/resources/cart/actions/applyCoupon';
import type { CartQuote, CheckoutQuote, CustomerAddress, OrderReceipt } from '../api/types';
import { Button } from '../components/ui/Button';
import { CouponField } from '../components/shop/CouponField';
import { ErrorState } from '../components/ui/ErrorState';
import { FloatingField } from '../components/ui/FloatingField';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { formatMoney } from '../components/ui/Price';
import { Seo } from '../components/ui/Seo';
import { StepProgress } from '../components/ui/StepProgress';
import { useAuth } from '../auth/AuthProvider';
import { useAsync } from '../hooks/useAsync';
import { useCart } from '../state/CartProvider';
import { useSite } from '../state/SiteProvider';
import { TrustBadgeSlot } from '../components/shop/TrustBadgeSlot';

interface AddressDraft {
  receiverName: string;
  phone: string;
  province: string;
  city: string;
  postalCode: string;
  line1: string;
}

const emptyDraft: AddressDraft = { receiverName: '', phone: '', province: '', city: '', postalCode: '', line1: '' };

/** A slot choice is one slot on one date: the same slot on two days is two different places. */
function slotKeyOf(slotId: string, date: string): string {
  return `${slotId}|${date}`;
}

export function CheckoutPage() {
  const navigate = useNavigate();
  const { settings } = useSite();
  const { cart, refresh, coupon, setCoupon } = useCart();
  const { isAuthenticated, status } = useAuth();
  const channels = useAsync((signal) => listPaymentChannels(signal), []);

  const [addressId, setAddressId] = useState('');
  const [draft, setDraft] = useState<AddressDraft>(emptyDraft);
  const [showAddressForm, setShowAddressForm] = useState(false);
  const [savingAddress, setSavingAddress] = useState(false);
  const [addressError, setAddressError] = useState<string | null>(null);
  const [guestDraft, setGuestDraft] = useState<AddressDraft>(emptyDraft);
  const [guestError, setGuestError] = useState<string | null>(null);
  const [guestFieldErrors, setGuestFieldErrors] = useState<Record<string, string>>({});

  const [methodId, setMethodId] = useState('');
  const [slotChoice, setSlotChoice] = useState('');
  const [channelId, setChannelId] = useState('');
  const [placing, setPlacing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [couponQuote, setCouponQuote] = useState<CartQuote | null>(null);
  const [couponNotice, setCouponNotice] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<OrderReceipt | null>(null);
  const [paymentError, setPaymentError] = useState<string | null>(null);
  const [paymentStartUnderReview, setPaymentStartUnderReview] = useState(false);
  const [paymentInFlight, setPaymentInFlight] = useState(false);
  const submitInFlight = useRef(false);
  const addressSaveInFlight = useRef(false);
  const paymentInFlightRef = useRef(false);
  // One key per checkout attempt: a retry after a network failure cannot create a second order.
  const idempotencyKey = useRef(crypto.randomUUID());

  const book = useAsync(
    (signal) => (isAuthenticated ? listAddresses(signal) : Promise.resolve<CustomerAddress[]>([])),
    [isAuthenticated]
  );

  useEffect(() => {
    if (!book.data?.length) return;
    setAddressId((current) => (book.data?.some((item) => item.id === current) ? current : book.data?.[0]?.id ?? ''));
  }, [book.data]);

  // Signed in: the server resolves the zone from the chosen address. Guest: from the typed city.
  const options = useAsync(
    (signal) => (isAuthenticated
      ? getCheckoutOptions({ addressId: addressId || null, subtotal: cart.subtotal }, signal)
      : Promise.resolve(null)),
    [isAuthenticated, addressId, cart.subtotal]
  );

  const guestDelivery = useAsync(
    (signal) => (!isAuthenticated && guestDraft.city.trim().length > 1
      ? listShippingOptions(guestDraft.city.trim(), cart.subtotal, signal)
      : Promise.resolve(null)),
    [isAuthenticated, guestDraft.city, cart.subtotal]
  );

  const delivery = isAuthenticated ? options.data?.delivery ?? null : guestDelivery.data;
  const deliveryLoading = isAuthenticated ? options.loading : guestDelivery.loading;
  const deliveryError = isAuthenticated ? options.error : guestDelivery.error;

  useEffect(() => {
    if (!delivery) {
      setMethodId('');
      setSlotChoice('');
      return;
    }
    setMethodId((current) => (delivery.methods.some((method) => method.id === current)
      ? current
      : delivery.methods[0]?.id ?? ''));
    setSlotChoice((current) => {
      const stillThere = delivery.slots.some((slot) => slotKeyOf(slot.id, slot.date) === current);
      if (stillThere) return current;
      const first = delivery.slots[0];
      return first ? slotKeyOf(first.id, first.date) : '';
    });
  }, [delivery]);

  useEffect(() => {
    if (!channels.data) return;
    setChannelId((current) => (channels.data?.some((channel) => channel.id === current)
      ? current
      : channels.data?.find((channel) => channel.kind === 'OnlineGateway')?.id ?? ''));
  }, [channels.data]);

  const chosenSlot = useMemo(() => {
    if (!delivery || !slotChoice) return null;
    return delivery.slots.find((slot) => slotKeyOf(slot.id, slot.date) === slotChoice) ?? null;
  }, [delivery, slotChoice]);

  const cartSignature = cart.items.map((line) => `${line.product.id}:${line.quantity}`).join('|');
  const couponItems = cart.items.map((line) => ({
    productId: line.product.id,
    quantity: line.quantity,
    expectedUnitPrice: line.product.price
  }));

  // D-11: the server prices the basket; the client never sends a price, so this summary is exactly
  // what the order will be charged, including shipping and tax.
  const quote = useAsync<CheckoutQuote | null>(
    (signal) => {
      if (!delivery || !methodId || cart.items.length === 0) return Promise.resolve(null);
      return quoteCheckout({
        addressId: isAuthenticated ? addressId || null : null,
        city: isAuthenticated ? null : guestDraft.city.trim(),
        items: cart.items.map((line) => ({ productId: line.product.id, quantity: line.quantity })),
        shippingMethodId: methodId,
        shippingZoneId: delivery.zoneId ?? null,
        deliverySlotId: chosenSlot?.id ?? null,
        couponCode: coupon?.code ?? null
      }, signal);
    },
    [delivery?.zoneId, methodId, slotChoice, cartSignature, coupon?.code, isAuthenticated, addressId, guestDraft.city]
  );

  // The coupon is re-validated against the current basket and delivery, so the summary can never
  // show a discount the server would refuse at order time (D-03, D-10).
  useEffect(() => {
    if (!coupon || !delivery?.zoneId || !methodId) {
      setCouponQuote(null);
      return;
    }
    let cancelled = false;
    applyCoupon({
      code: coupon.code,
      items: couponItems,
      shippingZoneId: delivery.zoneId,
      shippingMethodId: methodId,
      deliverySlotId: chosenSlot?.id ?? null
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
  }, [coupon, delivery?.zoneId, methodId, slotChoice, cartSignature]);

  const effectiveQuote = couponQuote ?? quote.data;

  async function saveAddress(): Promise<string | null> {
    if (addressSaveInFlight.current) return null;
    const missing = Object.entries(draft).find(([, value]) => !value.trim());
    if (missing) {
      setAddressError('همهٔ فیلدهای آدرس را کامل کنید.');
      return null;
    }
    addressSaveInFlight.current = true;
    setSavingAddress(true);
    setAddressError(null);
    try {
      const created = await createAddress({ ...draft, isDefault: !book.data?.length });
      setAddressId(created.id);
      setShowAddressForm(false);
      setDraft(emptyDraft);
      book.reload();
      return created.id;
    } catch (failure) {
      setAddressError(errorMessage(failure));
      return null;
    } finally {
      addressSaveInFlight.current = false;
      setSavingAddress(false);
    }
  }

  function validateGuest(): boolean {
    const missing = Object.entries(guestDraft).find(([, value]) => !value.trim());
    setGuestError(missing ? 'همهٔ فیلدهای آدرس را کامل کنید.' : null);
    return !missing;
  }

  async function pay(order: OrderReceipt) {
    if (!channelId || paymentInFlightRef.current) return;
    paymentInFlightRef.current = true;
    setPaymentInFlight(true);
    setPaymentError(null);
    setPaymentStartUnderReview(false);
    try {
      const payment = await startPayment(order.id, channelId);
      if (payment.redirectUrl) window.location.assign(payment.redirectUrl);
      else if (payment.status === 'paid') navigate('/orders');
      else setPaymentError('تلاش پرداخت قبلی ناموفق بوده است. برای شروع دوباره اقدام کنید.');
    } catch (failure) {
      // The order exists and stays payable: the customer gets a pay-again button instead of a
      // second order (D-15).
      const details = isApiError(failure) && typeof failure.details === 'object' && failure.details !== null
        ? failure.details as Record<string, unknown>
        : null;
      const underReview = details?.code === 'payment.start_under_review';
      setPaymentStartUnderReview(underReview);
      setPaymentError(underReview
        ? 'نتیجهٔ شروع پرداخت در حال بررسی است. درخواست پرداخت تازه‌ای ارسال نکنید.'
        : errorMessage(failure));
    } finally {
      paymentInFlightRef.current = false;
      setPaymentInFlight(false);
    }
  }

  async function submit() {
    if (!delivery || !methodId || cart.items.length === 0 || submitInFlight.current) return;
    submitInFlight.current = true;
    setPlacing(true);
    setError(null);

    try {
      let chosenAddressId = addressId;
      if (isAuthenticated) {
        if (!chosenAddressId) {
          chosenAddressId = (await saveAddress()) ?? '';
          if (!chosenAddressId) return;
        }
      } else if (!validateGuest()) {
        return;
      }

      const items = cart.items.map((line) => ({ productId: line.product.id, quantity: line.quantity }));
      const created = isAuthenticated
        ? await placeCheckoutOrder({
            addressId: chosenAddressId,
            paymentChannelId: channelId,
            items,
            shippingMethodId: methodId,
            shippingZoneId: delivery.zoneId ?? '',
            deliverySlotId: chosenSlot?.id ?? null,
            deliveryDate: chosenSlot?.date ?? null,
            couponCode: coupon?.code ?? null
          }, idempotencyKey.current)
        : await placeGuestOrder({
            address: guestDraft,
            paymentChannelId: channelId,
            items,
            shippingMethodId: methodId,
            shippingZoneId: delivery.zoneId ?? '',
            deliverySlotId: chosenSlot?.id ?? null,
            deliveryDate: chosenSlot?.date ?? null,
            couponCode: coupon?.code ?? null
          }, idempotencyKey.current);

      setReceipt(created);
      idempotencyKey.current = crypto.randomUUID();
      await refresh();
      await pay(created);
    } catch (failure) {
      setError(errorMessage(failure));
    } finally {
      submitInFlight.current = false;
      setPlacing(false);
    }
  }

  if (receipt) {
    return (
      <>
        <Seo title="سفارش ثبت شد | فروشگاه" noIndex />
        <section className="state-panel state-panel-success">
          <h1>سفارش شما ثبت شد</h1>
          <p>شماره سفارش: <strong dir="ltr">{receipt.orderNumber}</strong></p>
          <p>وضعیت: {receipt.status} · مبلغ: {formatMoney(receipt.total, receipt.currency)}</p>
          {paymentError ? <p className="inline-error" role="alert">{paymentError}</p> : null}
          <div className="hero-actions">
            {channelId && !paymentStartUnderReview ? (
              <Button loading={paymentInFlight} onClick={() => pay(receipt)}>{paymentError ? 'تلاش دوباره برای پرداخت' : 'پرداخت سفارش'}</Button>
            ) : null}
            {isAuthenticated ? <Link className="button button-secondary" to="/orders">پیگیری سفارش‌ها</Link> : null}
            <Link className="button button-secondary" to="/search">ادامه خرید</Link>
          </div>
          {!isAuthenticated ? (
            <p className="muted">برای پیگیری این سفارش، با همان شمارهٔ تماس با پشتیبانی در ارتباط باشید.</p>
          ) : null}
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

  const canSubmit = Boolean(delivery && methodId && quote.data && !placing && status !== 'loading');

  return (
    <>
      <Seo title="تسویه حساب | فروشگاه" noIndex />
      <header className="page-heading">
        {/* skill: progress-indicators - the user sees the whole checkout, not a counter. */}
        <StepProgress steps={['سبد خرید', 'ارسال و پرداخت', 'تأیید سفارش']} current={1} />
        <h1>تسویه حساب و ارسال</h1>
        {!isAuthenticated ? (
          <p className="muted">
            بدون حساب هم می‌توانید خرید کنید. برای پیگیری آسان‌تر سفارش‌ها می‌توانید <Link to="/login?returnTo=/checkout">وارد شوید</Link>.
          </p>
        ) : null}
      </header>

      <div className="checkout-layout checkout-page-layout">
        <form
          id="checkout-order-form"
          className="checkout-panel"
          onSubmit={(event) => {
            event.preventDefault();
            void submit();
          }}
          onInvalidCapture={(event) => {
            const field = event.target;
            if (field instanceof HTMLInputElement && field.name) {
              setGuestFieldErrors((current) => ({ ...current, [field.name]: 'این فیلد الزامی است.' }));
              if (field.form?.querySelector(':invalid') === field) field.focus();
            }
          }}
        >
          <h2>آدرس تحویل</h2>
          {isAuthenticated ? (
            <>
              {book.loading ? <PageSkeleton rows={1} /> : null}
              {book.error ? <ErrorState message={book.error} onRetry={book.reload} /> : null}
              <div className="checkout-address-list" role="radiogroup" aria-label="آدرس تحویل">
                {(book.data ?? []).map((address) => (
                  <label key={address.id} className={`method-card ${addressId === address.id ? 'selected' : ''}`}>
                    <input
                      type="radio"
                      name="delivery-address"
                      value={address.id}
                      checked={addressId === address.id}
                      onChange={() => setAddressId(address.id)}
                    />
                    <span>
                      <strong>{address.receiverName}</strong>
                      <small>{address.province}، {address.city} · {address.line1}</small>
                      <small dir="ltr">{address.phone}</small>
                    </span>
                    {address.isDefault ? <b>پیش‌فرض</b> : null}
                  </label>
                ))}
              </div>
              {!book.loading && (book.data?.length ?? 0) === 0 && !showAddressForm ? (
                <p className="muted">هنوز آدرسی ثبت نکرده‌اید. آدرس تحویل را وارد کنید.</p>
              ) : null}
              {showAddressForm || (book.data?.length ?? 0) === 0 ? (
                <div className="checkout-address-form">
                  <FloatingField label="نام تحویل‌گیرنده" value={draft.receiverName} autoComplete="name" enterKeyHint="next"
                    onChange={(next) => setDraft((current) => ({ ...current, receiverName: next }))} required />
                  <FloatingField label="شمارهٔ تماس" value={draft.phone} inputMode="tel" autoComplete="tel" enterKeyHint="next" dir="ltr"
                    onChange={(next) => setDraft((current) => ({ ...current, phone: next }))}
                    hint="۱۱ رقم، با ۰۹ شروع شود." required />
                  <FloatingField label="استان" value={draft.province} autoComplete="address-level1" enterKeyHint="next"
                    onChange={(next) => setDraft((current) => ({ ...current, province: next }))} required />
                  <FloatingField label="شهر" value={draft.city} autoComplete="address-level2" enterKeyHint="next"
                    onChange={(next) => setDraft((current) => ({ ...current, city: next }))} required />
                  <FloatingField label="کد پستی" value={draft.postalCode} inputMode="numeric" autoComplete="postal-code" enterKeyHint="next" dir="ltr"
                    onChange={(next) => setDraft((current) => ({ ...current, postalCode: next }))}
                    hint="۱۰ رقم." required />
                  <FloatingField label="نشانی کامل" value={draft.line1} autoComplete="street-address" enterKeyHint="done"
                    onChange={(next) => setDraft((current) => ({ ...current, line1: next }))} required />
                  {addressError ? <p className="inline-error" role="alert">{addressError}</p> : null}
                  <div className="hero-actions">
                    <Button loading={savingAddress} onClick={() => void saveAddress()}>ذخیرهٔ آدرس</Button>
                    {(book.data?.length ?? 0) > 0 ? (
                      <Button variant="ghost" onClick={() => { setShowAddressForm(false); setAddressError(null); }}>
                        انصراف
                      </Button>
                    ) : null}
                  </div>
                </div>
              ) : (
                <Button variant="ghost" onClick={() => setShowAddressForm(true)}>افزودن آدرس جدید</Button>
              )}
            </>
          ) : (
            <div className="checkout-address-form">
              <FloatingField label="نام تحویل‌گیرنده" name="receiverName" value={guestDraft.receiverName} error={guestFieldErrors.receiverName} autoComplete="name" enterKeyHint="next"
                onChange={(next) => { setGuestFieldErrors((current) => ({ ...current, receiverName: '' })); setGuestDraft((current) => ({ ...current, receiverName: next })); }} required />
              <FloatingField label="شمارهٔ تماس" name="phone" value={guestDraft.phone} error={guestFieldErrors.phone} inputMode="tel" autoComplete="tel" enterKeyHint="next" dir="ltr"
                onChange={(next) => { setGuestFieldErrors((current) => ({ ...current, phone: '' })); setGuestDraft((current) => ({ ...current, phone: next })); }}
                hint="۱۱ رقم، با ۰۹ شروع شود." required />
              <FloatingField label="استان" value={guestDraft.province} autoComplete="address-level1" enterKeyHint="next"
                onChange={(next) => setGuestDraft((current) => ({ ...current, province: next }))} required />
              <FloatingField label="شهر" value={guestDraft.city} autoComplete="address-level2" enterKeyHint="next"
                onChange={(next) => setGuestDraft((current) => ({ ...current, city: next }))}
                hint="ارسال فقط به شهرهای تحت پوشش انجام می‌شود." required />
              <FloatingField label="کد پستی" value={guestDraft.postalCode} inputMode="numeric" autoComplete="postal-code" enterKeyHint="next" dir="ltr"
                onChange={(next) => setGuestDraft((current) => ({ ...current, postalCode: next }))}
                hint="۱۰ رقم." required />
              <FloatingField label="نشانی کامل" value={guestDraft.line1} autoComplete="street-address" enterKeyHint="done"
                onChange={(next) => setGuestDraft((current) => ({ ...current, line1: next }))} required />
              {guestError ? <p className="inline-error" role="alert">{guestError}</p> : null}
            </div>
          )}

          <h2>روش ارسال</h2>
          {deliveryLoading ? <PageSkeleton rows={1} /> : null}
          {deliveryError ? <ErrorState message={deliveryError} onRetry={() => (isAuthenticated ? options.reload() : guestDelivery.reload())} /> : null}
          {!deliveryLoading && !deliveryError && !delivery ? (
            <p className="muted">
              {isAuthenticated ? 'برای این آدرس محدودهٔ ارسال تعریف نشده است.' : 'شهر را وارد کنید تا روش‌های ارسال نمایش داده شود.'}
            </p>
          ) : null}
          <div className="method-list">
            {(delivery?.methods ?? []).map((method) => (
              <label key={method.id} className={`method-card ${methodId === method.id ? 'selected' : ''}`}>
                <input
                  type="radio"
                  name="shipping-method"
                  value={method.id}
                  checked={methodId === method.id}
                  onChange={() => setMethodId(method.id)}
                />
                <span><strong>{method.name}</strong></span>
                <b>{method.fee === 0 ? 'رایگان' : formatMoney(method.fee, cart.currency)}</b>
              </label>
            ))}
          </div>

          <h2>بازهٔ تحویل</h2>
          {delivery && delivery.slots.length === 0 ? (
            <p className="muted">بازهٔ تحویلی برای این انتخاب موجود نیست.</p>
          ) : null}
          <div className="method-list">
            {(delivery?.slots ?? []).map((slot) => {
              const key = slotKeyOf(slot.id, slot.date);
              return (
                <label key={key} className={`method-card ${slotChoice === key ? 'selected' : ''}`}>
                  <input
                    type="radio"
                    name="delivery-slot"
                    value={key}
                    checked={slotChoice === key}
                    onChange={() => setSlotChoice(key)}
                  />
                  <span>
                    <strong>{slot.name}</strong>
                    <small>{slot.date}</small>
                  </span>
                  <b>{slot.remaining <= 3 ? `${slot.remaining} جای باقی‌مانده` : 'ظرفیت آزاد'}</b>
                </label>
              );
            })}
          </div>

          <h2>روش پرداخت</h2>
          {channels.loading ? <PageSkeleton rows={1} /> : null}
          {channels.data && channels.data.length === 0 ? (
            <p className="muted">روش پرداخت آنلاین فعالی ثبت نشده است؛ سفارش ثبت می‌شود و می‌توانید بعداً پرداخت کنید.</p>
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
        </form>

        <aside className="cart-summary">
          <h2>خلاصهٔ پرداخت</h2>
          <dl>
            <div><dt>جمع سبد</dt><dd>{formatMoney(effectiveQuote?.subtotal ?? cart.subtotal, cart.currency)}</dd></div>
            <div><dt>تخفیف</dt><dd>{formatMoney(effectiveQuote?.discount ?? cart.discount, cart.currency)}</dd></div>
            {effectiveQuote && effectiveQuote.tax > 0 ? (
              <div><dt>از جمله مالیات بر ارزش افزوده</dt><dd>{formatMoney(effectiveQuote.tax, cart.currency)}</dd></div>
            ) : null}
            <div>
              <dt>هزینهٔ ارسال</dt>
              <dd>{effectiveQuote ? (effectiveQuote.shipping === 0 ? 'رایگان' : formatMoney(effectiveQuote.shipping, cart.currency)) : '—'}</dd>
            </div>
            <div className="summary-total">
              <dt>مبلغ نهایی</dt>
              <dd>{formatMoney(effectiveQuote?.total ?? cart.subtotal - cart.discount, cart.currency)}</dd>
            </div>
          </dl>
          {/* skill: input-fields - the server explains why a code was rejected. */}
          <CouponField
            items={couponItems}
            currency={cart.currency}
            shippingZoneId={delivery?.zoneId ?? null}
            shippingMethodId={methodId}
            deliverySlotId={chosenSlot?.id ?? null}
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
          <Button className="checkout-submit" variant="glass" block type="submit" form="checkout-order-form" loading={placing} disabled={!canSubmit}>
            {placing ? 'در حال ثبت سفارش…' : 'ثبت نهایی سفارش'}
          </Button>
          <ul className="checkout-trust">
            <li>پرداخت امن از درگاه بانکی</li>
            <li>بازگشت کالا تا ۷ روز</li>
            <li>پشتیبانی تلفنی در ساعات کاری</li>
          </ul>
          <TrustBadgeSlot settings={settings} className="checkout-trust-badge" />
          <p className="muted">هزینهٔ نهایی ارسال در سرور محاسبه و تأیید می‌شود.</p>
        </aside>
      </div>
    </>
  );
}
