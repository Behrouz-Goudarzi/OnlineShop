// skill: input-fields (quantity stepper) + glass-neumorphism
// One stored base quantity: grams for weighted goods, pieces otherwise. All arithmetic is
// integer grams through lib/quantity, so no float ever accumulates. The display unit flips
// to kilograms past 1000 g by itself; shoppers cannot select a different display unit.
import { useMemo, useState } from 'react';
import { useLongPress } from '../../hooks/useLongPress';
import {
  formatNumber,
  formatQuantity,
  fromGrams,
  gramsPerKilogram,
  snapQuantity,
  type QuantityPolicy,
} from '../../lib/quantity';
import { formatMoney } from '../ui/Price';
import styles from './WeightSelector.module.css';

export interface WeightSelectorProps {
  /** Base quantity: grams for weighted products, pieces otherwise. */
  value: number;
  onChange: (next: number) => void;
  policy: QuantityPolicy;
  /** Price per kilogram for weighted goods, per piece otherwise. */
  unitPrice: number;
  currency?: string;
  unitTitle?: string | null;
  busy?: boolean;
  label: string;
}

/** Preset weights in grams; only the ones the admin's policy allows are rendered. */
const presetGrams = [250, 500, 1000, 2000];

export function WeightSelector({
  value,
  onChange,
  policy,
  unitPrice,
  currency = 'TOM',
  unitTitle,
  busy = false,
  label,
}: WeightSelectorProps) {
  const byWeight = Boolean(policy.byWeight);
  const min = Math.max(1, Math.round(policy.minimumQuantity));
  const step = Math.max(1, Math.round(policy.step));
  const max = Math.max(min, Math.round(policy.maximumQuantity));

  const [hint, setHint] = useState<string | null>(null);

  const unit = byWeight && value >= gramsPerKilogram ? 'kilogram' : 'gram';
  const unitLabel = byWeight ? (unit === 'kilogram' ? 'کیلوگرم' : 'گرم') : unitTitle?.trim() || 'عدد';
  const shown = fromGrams(value, unit);

  const presets = useMemo(() => {
    if (!byWeight) return [];
    return presetGrams.filter((grams) => grams >= min && grams <= max && (grams - min) % step === 0);
  }, [byWeight, min, max, step]);

  // Weighted prices are per kilogram; apply the highest eligible quantity tier to this live total.
  const baseTotal = byWeight ? (unitPrice * value) / gramsPerKilogram : unitPrice * value;
  const activeTier = [...(policy.discountTiers ?? [])]
    .sort((a, b) => b.minimumQuantity - a.minimumQuantity)
    .find((tier) => value >= tier.minimumQuantity);
  const total = Math.round(baseTotal * (1 - (activeTier?.percent ?? 0) / 100));
  const discountHint = activeTier ? `${activeTier.percent.toLocaleString('fa-IR')}٪ تخفیف پلکانی اعمال شد` : null;

  const progress = max > min ? Math.min(1, Math.max(0, (value - min) / (max - min))) : 1;
  const announcement = `${formatQuantity(value, policy, unitTitle)}، مبلغ ${formatMoney(total, currency)}`;

  function stepBy(direction: 1 | -1) {
    setHint(null);
    onChange(snapQuantity(value + direction * step, policy));
  }

  const stepDown = () => stepBy(-1);
  const stepUp = () => stepBy(1);

  // Hold to repeat; the click that follows a long press is swallowed by the hook.
  const minusPress = useLongPress({
    onLongPress: stepDown,
    onRepeat: stepDown,
    delay: 350,
    interval: 90,
    disabled: busy || value <= min,
  });
  const plusPress = useLongPress({
    onLongPress: stepUp,
    onRepeat: stepUp,
    delay: 350,
    interval: 90,
    disabled: busy || value >= max,
  });

  return (
    <div className={styles.root}>
      <div className={styles.head}>
        <span className={styles.label}>{label}</span>
      </div>

      <div className={styles.stepper} role="group" aria-label={label}>
        <button
          type="button"
          className={styles.stepButton}
          aria-label="کاهش مقدار"
          disabled={busy || value <= min}
          onClick={stepDown}
          {...minusPress.handlers}
        >
          −
        </button>

        <div className={styles.field}>
          <output
            className={styles.input}
            aria-label={`${label} به ${unitLabel}`}
          >{formatNumber(shown)}</output>
          <span className={styles.unitSuffix} aria-hidden="true">
            {unitLabel}
          </span>
        </div>

        <button
          type="button"
          className={styles.stepButton}
          aria-label="افزایش مقدار"
          disabled={busy || value >= max}
          onClick={stepUp}
          {...plusPress.handlers}
        >
          +
        </button>
      </div>

      {presets.length > 0 ? (
        <div className={styles.presets} role="group" aria-label="مقدارهای پیشنهادی">
          {presets.map((grams) => (
            <button
              key={grams}
              type="button"
              className={`${styles.preset} ${grams === value ? styles.presetActive : ''}`.trim()}
              aria-pressed={grams === value}
              onClick={() => {
                setHint(null);
                onChange(grams);
              }}
            >
              {grams >= gramsPerKilogram ? `${formatNumber(grams / gramsPerKilogram)} کیلوگرم` : `${formatNumber(grams)} گرم`}
            </button>
          ))}
        </div>
      ) : null}

      <div className={styles.progress} aria-hidden="true">
        <span className={styles.progressFill} style={{ transform: `scaleX(${progress})` }} />
      </div>

      <div className={styles.meta}>
        {byWeight ? (
          <>
            <span>حداقل {formatNumber(min)} گرم</span>
            <span>هر گام {formatNumber(step)} گرم</span>
            <span>حداکثر {formatNumber(max)} گرم</span>
          </>
        ) : (
          <span>
            حداقل {formatNumber(min)} · حداکثر {formatNumber(max)} {unitLabel}
          </span>
        )}
      </div>

      {hint ? <p className={styles.hint}>{hint}</p> : null}

      <div className={styles.total}>
        <span className={styles.totalLabel}>{discountHint ?? 'مبلغ این مقدار'}</span>
        <strong key={value} className={styles.totalValue}>
          {formatMoney(total, currency)}
        </strong>
      </div>

      <p className={styles.live} aria-live="polite">
        {announcement}
      </p>
    </div>
  );
}
