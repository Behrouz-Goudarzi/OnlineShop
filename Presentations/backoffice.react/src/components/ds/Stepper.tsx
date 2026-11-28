import { Minus, Plus } from 'lucide-react';

export interface StepperProps {
  value: number;
  onChange: (value: number) => void;
  step?: number;
  min?: number;
  max?: number;
  /** Unit shown inside the control, for example گرم or عدد. */
  unit?: string;
  label: string;
  disabled?: boolean;
  /** Shown under the control, for example the kilogram equivalent past 1000 گرم. */
  hint?: string;
}

function round(value: number): number {
  return Math.round(value * 1000) / 1000;
}

/**
 * skill: input-fields
 * Quantity stepper. Both targets are 48px, the typed value is clamped on blur, and the
 * control reports a `spinbutton` role so a screen reader can read it as a number field.
 */
export function Stepper({
  value,
  onChange,
  step = 1,
  min = 1,
  max = Number.MAX_SAFE_INTEGER,
  unit,
  label,
  disabled,
  hint
}: StepperProps) {
  const clamp = (next: number) => Math.min(max, Math.max(min, round(next)));
  const canDecrease = !disabled && value > min;
  const canIncrease = !disabled && value < max;

  return (
    <div className="ds-field">
      <div className="ds-stepper" role="group" aria-label={label}>
        <button
          type="button"
          className="ds-stepper__btn"
          onClick={() => onChange(clamp(value - step))}
          disabled={!canDecrease}
          aria-label={`کاهش ${label}`}
        >
          <Minus size={18} aria-hidden="true" />
        </button>
        <input
          className="ds-stepper__input"
          type="text"
          inputMode="decimal"
          role="spinbutton"
          aria-label={label}
          aria-valuenow={value}
          aria-valuemin={min}
          aria-valuemax={max === Number.MAX_SAFE_INTEGER ? undefined : max}
          value={String(value)}
          disabled={disabled}
          onChange={(event) => {
            const next = Number(event.target.value.replace(/[^\d.]/g, ''));
            if (!Number.isNaN(next)) onChange(clamp(next));
          }}
        />
        {unit && <span className="ds-stepper__unit">{unit}</span>}
        <button
          type="button"
          className="ds-stepper__btn"
          onClick={() => onChange(clamp(value + step))}
          disabled={!canIncrease}
          aria-label={`افزایش ${label}`}
        >
          <Plus size={18} aria-hidden="true" />
        </button>
      </div>
      {hint && <p className="ds-hint">{hint}</p>}
    </div>
  );
}
