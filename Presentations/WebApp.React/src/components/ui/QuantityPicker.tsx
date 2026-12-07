// skill: input-fields (quantity stepper)
// The stored value is always the base unit — grams for weighted goods, pieces otherwise.
// The unit is not a choice: past 1000 grams the same value reads as kilograms.
import { useEffect, useState } from 'react';
import {
  formatNumber,
  fromGrams,
  parseQuantityInput,
  snapQuantity,
  toGrams,
  toInputValue,
  type QuantityPolicy,
  type WeightUnit
} from '../../lib/quantity';

export interface QuantityPickerProps {
  /** Base quantity: grams for weighted products, pieces otherwise. */
  value: number;
  onChange: (next: number) => void;
  policy: QuantityPolicy;
  unitTitle?: string | null;
  busy?: boolean;
  label: string;
}

export function QuantityPicker({ value, onChange, policy, unitTitle, busy = false, label }: QuantityPickerProps) {
  const byWeight = Boolean(policy.byWeight);
  const [draft, setDraft] = useState<string | null>(null);

  useEffect(() => {
    setDraft(null);
  }, [value]);

  const min = Math.max(1, Math.round(policy.minimumQuantity));
  const step = Math.max(1, Math.round(policy.step));
  const max = Math.max(min, Math.round(policy.maximumQuantity));
  // 1000 grams and up is shown in kilograms; the operator never picks a unit.
  const unit: WeightUnit = byWeight && value >= 1000 ? 'kilogram' : 'gram';
  const unitLabel = byWeight ? (unit === 'kilogram' ? 'کیلوگرم' : 'گرم') : unitTitle?.trim() || 'عدد';
  const shown = fromGrams(value, unit);

  function commit(raw: string | null) {
    if (raw === null || raw.trim() === '') {
      setDraft(null);
      return;
    }

    const parsed = parseQuantityInput(raw);
    setDraft(null);
    if (parsed === null) return;
    onChange(snapQuantity(toGrams(parsed, unit), policy));
  }

  return (
    <div className="quantity-picker">
      <div className="stepper" role="group" aria-label={label}>
        <button
          type="button"
          aria-label="کاهش مقدار"
          disabled={busy || value <= min}
          onClick={() => onChange(snapQuantity(value - step, policy))}
        >
          −
        </button>
        <input
          className="stepper-input"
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
        <span className="stepper-unit" aria-hidden="true">{unitLabel}</span>
        <button
          type="button"
          aria-label="افزایش مقدار"
          disabled={busy || value >= max}
          onClick={() => onChange(snapQuantity(value + step, policy))}
        >
          +
        </button>
      </div>

      {byWeight ? (
        <p className="quantity-hint muted">
          حداقل {formatNumber(min)} گرم · هر گام {formatNumber(step)} گرم
        </p>
      ) : null}

      {value >= max ? (
        <p className="quantity-hint muted" role="status">
          به حداکثر مقدار مجاز رسیده‌اید: {formatNumber(fromGrams(max, unit))} {unitLabel}
        </p>
      ) : null}
    </div>
  );
}
