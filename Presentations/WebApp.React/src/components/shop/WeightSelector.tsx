// skill: input-fields (quantity stepper) + glass-neumorphism
// One stored base quantity: grams for weighted goods, pieces otherwise. All arithmetic is
// integer grams through lib/quantity, so no float ever accumulates. The display unit flips
// to kilograms past 1000 g by itself; the toggle only overrides that choice.
import { useEffect, useMemo, useState } from 'react';
import { useLongPress } from '../../hooks/useLongPress';
import {
  formatNumber,
  formatQuantity,
  fromGrams,
  gramsPerKilogram,
  parseQuantityInput,
  snapQuantity,
  toGrams,
  toInputValue,
  type QuantityPolicy,
  type WeightUnit,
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

  const [draft, setDraft] = useState<string | null>(null);
  const [hint, setHint] = useState<string | null>(null);
  const [manualUnit, setManualUnit] = useState<WeightUnit | null>(null);

  useEffect(() => setDraft(null), [value]);

  // Automatic unit: 1000 g and up reads as kilograms until the shopper overrides it.
  const autoUnit: WeightUnit = byWeight && value >= gramsPerKilogram ? 'kilogram' : 'gram';
  const unit: WeightUnit = manualUnit ?? autoUnit;
  const unitLabel = byWeight ? (unit === 'kilogram' ? 'کیلوگرم' : 'گرم') : unitTitle?.trim() || 'عدد';
  const shown = fromGrams(value, unit);

  const presets = useMemo(() => {
    if (!byWeight) return [];
    return presetGrams.filter((grams) => grams >= min && grams <= max && (grams - min) % step === 0);
  }, [byWeight, min, max, step]);

  // Weighted prices are per kilogram, so the live total is a ratio of the stored grams.
  const total = Math.round(byWeight ? (unitPrice * value) / gramsPerKilogram : unitPrice * value);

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

  function commit(raw: string) {
    setDraft(null);
    const parsed = parseQuantityInput(raw);
    if (parsed === null) {
      setHint('یک عدد معتبر وارد کنید؛ مقدار قبلی حفظ شد.');
      return;
    }

    const grams = toGrams(parsed, unit);
    const snapped = snapQuantity(grams, policy);
    setHint(
      snapped === grams
        ? null
        : `مقدار به نزدیک‌ترین گام مجاز (${formatQuantity(snapped, policy, unitTitle)}) تنظیم شد.`,
    );
    onChange(snapped);
  }

  return (
    <div className={styles.root}>
      <div className={styles.head}>
        <span className={styles.label}>{label}</span>
        {byWeight ? (
          <div className={styles.unitToggle} role="group" aria-label="واحد نمایش مقدار">
            <button
              type="button"
              className={`${styles.unitButton} ${unit === 'gram' ? styles.unitActive : ''}`.trim()}
              aria-pressed={unit === 'gram'}
              onClick={() => setManualUnit('gram')}
            >
              گرم
            </button>
            <button
              type="button"
              className={`${styles.unitButton} ${unit === 'kilogram' ? styles.unitActive : ''}`.trim()}
              aria-pressed={unit === 'kilogram'}
              onClick={() => setManualUnit('kilogram')}
            >
              کیلوگرم
            </button>
          </div>
        ) : null}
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
          <input
            className={styles.input}
            type="number"
            inputMode="decimal"
            aria-label={`${label} به ${unitLabel}`}
            value={draft ?? toInputValue(shown)}
            min={fromGrams(min, unit)}
            max={fromGrams(max, unit)}
            step={fromGrams(step, unit)}
            disabled={busy}
            onChange={(event) => setDraft(event.target.value)}
            onBlur={(event) => commit(event.target.value)}
            onKeyDown={(event) => {
              if (event.key === 'Enter') {
                event.preventDefault();
                commit((event.target as HTMLInputElement).value);
              }
            }}
          />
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
        <span className={styles.totalLabel}>مبلغ این مقدار</span>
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
