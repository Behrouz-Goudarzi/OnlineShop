// skill: input-fields (quantity stepper)
// 48px targets, clamped to the product policy, disabled at the bounds, value announced politely.
export interface StepperProps {
  value: number;
  onChange: (next: number) => void;
  min?: number;
  max?: number;
  step?: number;
  busy?: boolean;
  label: string;
  unit?: string;
}

export function Stepper({ value, onChange, min = 1, max = 99, step = 1, busy = false, label, unit }: StepperProps) {
  const clamp = (next: number) => Math.min(max, Math.max(min, next));

  return (
    <div className="stepper" role="group" aria-label={label}>
      <button
        type="button"
        aria-label="کاهش تعداد"
        disabled={busy || value <= min}
        onClick={() => onChange(clamp(value - step))}
      >
        −
      </button>
      <output aria-live="polite">
        {value}
        {unit ? <small className="stepper-unit">{unit}</small> : null}
      </output>
      <button
        type="button"
        aria-label="افزایش تعداد"
        disabled={busy || value >= max}
        onClick={() => onChange(clamp(value + step))}
      >
        +
      </button>
    </div>
  );
}
