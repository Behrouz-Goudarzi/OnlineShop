// skill: trust-badges
// Exactly five promises, no invented claims: authenticity, fast delivery, easy returns,
// secure payment and freshness.
import { Icon, type IconName } from '../../icons/Icon';
import styles from './TrustBadges.module.css';

interface TrustBadge {
  icon: IconName;
  label: string;
}

const badges: TrustBadge[] = [
  { icon: 'Verified', label: 'اصالت کالا' },
  { icon: 'Truck', label: 'ارسال سریع' },
  { icon: 'Back', label: 'بازگشت آسان' },
  { icon: 'Lock', label: 'پرداخت امن' },
  { icon: 'Leaf', label: 'تازگی تضمینی' },
];

export interface TrustBadgesProps {
  /** `row` wraps as chips, `grid` spreads them evenly. */
  variant?: 'row' | 'grid';
  className?: string;
}

export function TrustBadges({ variant = 'row', className }: TrustBadgesProps) {
  return (
    <ul className={`${styles.list} ${variant === 'grid' ? styles.grid : ''} ${className ?? ''}`.trim()}>
      {badges.map((badge) => (
        <li key={badge.label} className={styles.item}>
          <span className={styles.icon} aria-hidden="true">
            <Icon name={badge.icon} size={16} />
          </span>
          {badge.label}
        </li>
      ))}
    </ul>
  );
}
