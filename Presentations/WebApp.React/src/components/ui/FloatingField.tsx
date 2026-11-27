// skill: input-fields
// Floating label (never a placeholder-only field), 48px control, inline error wired with
// aria-invalid + aria-describedby, and dir="ltr" for email, password and codes in an RTL page.
import { useId, useState, type InputHTMLAttributes } from 'react';
import { Icon } from '../../icons/Icon';

export interface FloatingFieldProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'value' | 'onChange' | 'placeholder'> {
  label: string;
  value: string;
  onChange: (next: string) => void;
  error?: string | null;
  hint?: string;
}

export function FloatingField({
  label,
  value,
  onChange,
  error,
  hint,
  id,
  className = '',
  ...rest
}: FloatingFieldProps) {
  const generatedId = useId();
  const fieldId = id ?? generatedId;
  const hintId = `${fieldId}-hint`;
  const errorId = `${fieldId}-error`;
  const describedBy = [hint ? hintId : null, error ? errorId : null].filter(Boolean).join(' ') || undefined;

  return (
    <div className={`field${error ? ' has-error' : ''} ${className}`.trim()}>
      <input
        id={fieldId}
        value={value}
        placeholder=" "
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy}
        onChange={(event) => onChange(event.target.value)}
        {...rest}
      />
      <label htmlFor={fieldId}>{label}</label>
      {hint ? <p className="field-hint" id={hintId}>{hint}</p> : null}
      {error ? <p className="field-error" id={errorId} role="alert">{error}</p> : null}
    </div>
  );
}

export interface PasswordFieldProps {
  label: string;
  value: string;
  onChange: (next: string) => void;
  error?: string | null;
  autoComplete?: string;
  required?: boolean;
  id?: string;
  onBlur?: () => void;
}

/**
 * Password with a 48px show/hide toggle and a strength meter. The meter reflects only
 * measurable properties (length and character classes) so it never claims more than it knows.
 */
export function PasswordField({ label, value, onChange, error, autoComplete = 'current-password', required, id, onBlur }: PasswordFieldProps) {
  const [visible, setVisible] = useState(false);
  const checks = [value.length >= 8, /[A-Z]/.test(value), /[a-z]/.test(value), /\d/.test(value)];
  const score = checks.filter(Boolean).length;

  return (
    <div className="field-with-action">
      <FloatingField
        id={id}
        label={label}
        type={visible ? 'text' : 'password'}
        dir="ltr"
        value={value}
        onChange={onChange}
        error={error}
        autoComplete={autoComplete}
        required={required}
        onBlur={onBlur}
      />
      <button
        type="button"
        className="field-action"
        aria-pressed={visible}
        aria-label={visible ? 'پنهان کردن رمز عبور' : 'نمایش رمز عبور'}
        onClick={() => setVisible((current) => !current)}
      >
        <Icon name={visible ? 'Hide' : 'Show'} size={20} />
      </button>
      <div className="strength" data-score={score} aria-hidden="true">
        {[1, 2, 3, 4].map((step) => (
          <span key={step} className={score >= step ? 'on' : undefined} />
        ))}
      </div>
    </div>
  );
}
