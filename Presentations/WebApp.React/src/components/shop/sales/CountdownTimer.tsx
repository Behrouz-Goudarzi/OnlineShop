// skill: sales-boosters
// Counts down to the configured deal end. Renders nothing when no date is configured, when
// the date is unparsable, or when the deal has already ended.
import { useEffect, useState } from 'react';
import { dealEndsAt } from '../../../config/storefront';
import { formatNumber } from '../../../lib/quantity';
import styles from './CountdownTimer.module.css';

export interface CountdownTimerProps {
  /** ISO 8601 end of the deal. Defaults to the storefront config. */
  endsAt?: string | null;
  className?: string;
}

function split(remainingMs: number) {
  const totalSeconds = Math.max(0, Math.floor(remainingMs / 1000));
  return {
    days: Math.floor(totalSeconds / 86400),
    hours: Math.floor((totalSeconds % 86400) / 3600),
    minutes: Math.floor((totalSeconds % 3600) / 60),
    seconds: totalSeconds % 60,
  };
}

export function CountdownTimer({ endsAt = dealEndsAt, className }: CountdownTimerProps) {
  const target = endsAt ? Date.parse(endsAt) : Number.NaN;
  const valid = Number.isFinite(target);
  const [now, setNow] = useState(() => Date.now());

  useEffect(() => {
    if (!valid) return;
    const timer = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, [valid]);

  if (!valid) return null;

  const remaining = target - now;
  if (remaining <= 0) return null;

  const parts = split(remaining);
  const boxes = [
    { value: parts.days, label: 'روز' },
    { value: parts.hours, label: 'ساعت' },
    { value: parts.minutes, label: 'دقیقه' },
    { value: parts.seconds, label: 'ثانیه' },
  ];

  return (
    <div
      className={`${styles.timer} ${className ?? ''}`.trim()}
      role="timer"
      aria-label={`زمان باقی‌مانده: ${formatNumber(parts.days)} روز و ${formatNumber(parts.hours)} ساعت`}
    >
      {boxes.map((box) => (
        <span key={box.label} className={styles.unit}>
          <span className={styles.value}>{formatNumber(box.value)}</span>
          <span className={styles.label}>{box.label}</span>
        </span>
      ))}
    </div>
  );
}
