// skill: sales-boosters
// Rotating social proof. Renders nothing while the configured list is empty, so no claim
// appears until someone deliberately fills src/config/storefront.ts.
import { useEffect, useState } from 'react';
import { recentPurchases, type RecentPurchase } from '../../../config/storefront';
import { useReducedMotion } from '../../../hooks/useReducedMotion';
import { Icon } from '../../../icons/Icon';
import { formatNumber } from '../../../lib/quantity';
import styles from './RecentlyPurchasedToast.module.css';

export interface RecentlyPurchasedToastProps {
  purchases?: RecentPurchase[];
  /** Milliseconds each entry stays on screen. */
  intervalMs?: number;
}

export function RecentlyPurchasedToast({
  purchases = recentPurchases,
  intervalMs = 7000,
}: RecentlyPurchasedToastProps) {
  const [index, setIndex] = useState(0);
  const [dismissed, setDismissed] = useState(false);
  const reduced = useReducedMotion();

  useEffect(() => {
    if (purchases.length < 2 || reduced) return;
    const timer = window.setInterval(() => setIndex((current) => (current + 1) % purchases.length), intervalMs);
    return () => window.clearInterval(timer);
  }, [purchases.length, intervalMs, reduced]);

  if (purchases.length === 0 || dismissed) return null;

  const current = purchases[index] ?? purchases[0];
  if (!current) return null;

  return (
    <div className={styles.toast} role="status" aria-live="polite">
      <span className={styles.icon} aria-hidden="true">
        <Icon name="Basket" size={16} />
      </span>
      <p className={styles.text}>
        <span className={styles.name}>{current.productName}</span> — {formatNumber(current.minutesAgo)} دقیقه پیش خریداری شد.
      </p>
      <button type="button" className={styles.close} aria-label="بستن پیام خرید اخیر" onClick={() => setDismissed(true)}>
        <Icon name="Close" size={16} />
      </button>
    </div>
  );
}
