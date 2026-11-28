// skill: input-fields / button-system
// One coupon per order (D-03). The code is validated on the server against the discounted
// subtotal, so the field only reports the result: the accepted code with its amount, or the
// exact reason the server gave for rejecting it.
import { useState, type FormEvent } from 'react';
import { applyCoupon } from '../../api/resources/cart/actions/applyCoupon';
import { errorMessage } from '../../api/errors';
import type { AppliedCoupon, CartQuote, CartQuoteItemRequest } from '../../api/types';
import { formatMoney } from '../ui/Price';
import { Icon } from '../../icons/Icon';
import styles from './CouponField.module.css';

export interface CouponFieldProps {
  /** Product ids and quantities only; the server owns every price (D-11). */
  items: CartQuoteItemRequest[];
  currency: string;
  shippingZoneId?: string | null;
  shippingMethodId?: string | null;
  deliverySlotId?: string | null;
  /** The accepted coupon, or null when none is applied. */
  applied: AppliedCoupon | null;
  onApplied: (coupon: AppliedCoupon, quote: CartQuote) => void;
  onCleared: () => void;
}

export function CouponField({
  items,
  currency,
  shippingZoneId,
  shippingMethodId,
  deliverySlotId,
  applied,
  onApplied,
  onCleared
}: CouponFieldProps) {
  const [code, setCode] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function submit(event: FormEvent) {
    event.preventDefault();
    const trimmed = code.trim();
    if (!trimmed || busy || items.length === 0) return;
    setBusy(true);
    setError(null);
    try {
      const result = await applyCoupon({
        code: trimmed,
        items,
        shippingZoneId: shippingZoneId ?? null,
        shippingMethodId: shippingMethodId ?? null,
        deliverySlotId: deliverySlotId ?? null
      });
      onApplied(result.coupon, result.quote);
      setCode('');
    } catch (cause) {
      setError(errorMessage(cause));
    } finally {
      setBusy(false);
    }
  }

  if (applied) {
    return (
      <div className={styles.applied} role="status">
        <Icon name="Coupon" size={20} />
        <span>
          کد <b dir="ltr">{applied.code}</b> اعمال شد؛ {formatMoney(applied.discount, currency)} تخفیف
        </span>
        <button type="button" className={styles.clear} onClick={onCleared} disabled={busy}>
          حذف کد
        </button>
      </div>
    );
  }

  return (
    <form className={styles.form} onSubmit={submit} noValidate>
      <label className={styles.label} htmlFor="coupon-code">کد تخفیف</label>
      <div className={styles.row}>
        <input
          id="coupon-code"
          className={styles.input}
          value={code}
          onChange={(event) => {
            setCode(event.target.value.toUpperCase());
            if (error) setError(null);
          }}
          dir="ltr"
          inputMode="text"
          autoComplete="off"
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? 'coupon-code-error' : 'coupon-code-hint'}
          placeholder="مثلاً NOWRUZ"
        />
        <button type="submit" className={styles.submit} disabled={busy || !code.trim()} aria-busy={busy || undefined}>
          {busy ? 'بررسی…' : 'اعمال'}
        </button>
      </div>
      {error ? (
        <p className={styles.error} id="coupon-code-error" role="alert">{error}</p>
      ) : (
        <p className={styles.hint} id="coupon-code-hint">هر سفارش یک کد تخفیف می‌پذیرد.</p>
      )}
    </form>
  );
}
