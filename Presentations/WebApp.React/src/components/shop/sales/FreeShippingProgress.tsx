// skill: sales-boosters
// Shows how far the basket is from free shipping. Renders nothing unless a positive
// threshold is configured in src/config/storefront.ts.
import { freeShippingThreshold } from '../../../config/storefront';
import { formatMoney } from '../../ui/Price';
import styles from './FreeShippingProgress.module.css';

export interface FreeShippingProgressProps {
  /** Current basket subtotal in the store currency. */
  subtotal: number;
  currency?: string;
  /** Overrides the configured threshold. */
  threshold?: number | null;
}

export function FreeShippingProgress({ subtotal, currency = 'TOM', threshold = freeShippingThreshold }: FreeShippingProgressProps) {
  if (threshold === null || threshold <= 0) return null;

  const progress = Math.min(1, Math.max(0, subtotal / threshold));
  const remaining = Math.max(0, threshold - subtotal);
  const done = remaining === 0;

  return (
    <div className={`${styles.wrap} ${done ? styles.done : ''}`.trim()}>
      <p className={styles.text}>
        {done ? (
          'ارسال این سفارش رایگان است.'
        ) : (
          <>
            <span className={styles.amount}>{formatMoney(remaining, currency)}</span> تا ارسال رایگان
          </>
        )}
      </p>
      <div className={styles.track} aria-hidden="true">
        <span className={styles.fill} style={{ transform: `scaleX(${progress})` }} />
      </div>
      <span className="visually-hidden" aria-live="polite">
        {done ? 'ارسال رایگان فعال شد.' : `${formatMoney(remaining, currency)} تا ارسال رایگان باقی مانده است.`}
      </span>
    </div>
  );
}
