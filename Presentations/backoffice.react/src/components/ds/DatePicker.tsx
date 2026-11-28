import { useId } from 'react';
import { CalendarDays } from 'lucide-react';
import { addDaysIso, toGregorianLabel, toJalaliLabel, todayIso } from '../../lib/jalali';

export interface DatePreset {
  label: string;
  /** A resolver so a preset such as «۷ روز گذشته» always means the last seven days. */
  resolve: () => string;
}

export interface DatePickerProps {
  label: string;
  value: string;
  onChange: (value: string) => void;
  hint?: string;
  error?: string | null;
  disabled?: boolean;
  required?: boolean;
  /** Quick ranges. Defaults to today / 7 days / 30 days, the three the reports use. */
  presets?: DatePreset[];
}

const defaultPresets: DatePreset[] = [
  { label: 'امروز', resolve: () => todayIso() },
  { label: '۷ روز گذشته', resolve: () => addDaysIso(todayIso(), -6) },
  { label: '۳۰ روز گذشته', resolve: () => addDaysIso(todayIso(), -29) }
];

/**
 * skill: input-fields
 * One control, two calendars: the native date input stays Gregorian because that is what
 * the browser and the API agree on, and the label under it shows the same day in Jalali
 * and in Persian-digit Gregorian so the reader never has to convert by hand.
 */
export function DatePicker({
  label,
  value,
  onChange,
  hint,
  error,
  disabled,
  required,
  presets = defaultPresets
}: DatePickerProps) {
  const id = useId();
  const hintId = hint ? `${id}-hint` : undefined;
  const errorId = error ? `${id}-error` : undefined;

  return (
    <div className="ds-field">
      <label className="ds-label" htmlFor={id}>
        {label}
        {required && <span className="ds-label__required" aria-hidden="true">*</span>}
      </label>
      <div className="ds-datepicker">
        <div className="ds-datepicker__row">
          <input
            id={id}
            className="ds-input"
            type="date"
            value={value}
            disabled={disabled}
            required={required}
            aria-invalid={error ? true : undefined}
            aria-describedby={error ? errorId : hint ? hintId : undefined}
            onChange={(event) => onChange(event.target.value)}
          />
          <button
            type="button"
            className="ds-chip"
            onClick={() => onChange(todayIso())}
            disabled={disabled}
          >
            <CalendarDays size={14} aria-hidden="true" /> امروز
          </button>
        </div>
        {value && (
          <p className="ds-datepicker__readout">
            <span>شمسی: <strong>{toJalaliLabel(value) || '—'}</strong></span>
            <span>میلادی: <strong>{toGregorianLabel(value) || value}</strong></span>
          </p>
        )}
        {presets.length > 0 && (
          <div className="ds-datepicker__presets">
            {presets.map((preset) => (
              <button
                key={preset.label}
                type="button"
                className="ds-chip"
                disabled={disabled}
                aria-pressed={value === preset.resolve()}
                onClick={() => onChange(preset.resolve())}
              >
                {preset.label}
              </button>
            ))}
          </div>
        )}
      </div>
      {error ? <p className="ds-error" id={errorId} role="alert">{error}</p> : hint ? <p className="ds-hint" id={hintId}>{hint}</p> : null}
    </div>
  );
}
