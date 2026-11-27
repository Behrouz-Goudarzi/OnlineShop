import { useId } from 'react';

export interface SwitchProps {
  label: string;
  checked: boolean;
  onChange: (checked: boolean) => void;
  disabled?: boolean;
  hint?: string;
}

/**
 * skill: input-fields
 * A real checkbox under the visual track, so keyboard, screen readers and form
 * semantics all keep working.
 */
export function Switch({ label, checked, onChange, disabled, hint }: SwitchProps) {
  const id = useId();
  return (
    <div className="ds-field">
      <label className="ds-switch" htmlFor={id}>
        <input
          id={id}
          type="checkbox"
          role="switch"
          checked={checked}
          disabled={disabled}
          aria-describedby={hint ? `${id}-hint` : undefined}
          onChange={(event) => onChange(event.target.checked)}
        />
        <span className="ds-switch__track" aria-hidden="true" />
        <span className="ds-label">{label}</span>
      </label>
      {hint && <p className="ds-hint" id={`${id}-hint`}>{hint}</p>}
    </div>
  );
}
