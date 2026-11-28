import type { ButtonHTMLAttributes } from 'react';

export interface NeuToggleProps
  extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'onChange' | 'onClick' | 'type'> {
  checked: boolean;
  label: string;
  onCheckedChange: (checked: boolean) => void;
}

/** A controlled, keyboard-operable switch with a 48px touch target and explicit ARIA state. */
export function NeuToggle({ checked, label, onCheckedChange, className, ...buttonProps }: NeuToggleProps) {
  const classes = ['neu-toggle', className].filter(Boolean).join(' ');

  return (
    <button
      {...buttonProps}
      type="button"
      role="switch"
      aria-label={label}
      aria-checked={checked}
      className={classes}
      onClick={() => onCheckedChange(!checked)}
    >
      <span className="neu-toggle__track" aria-hidden="true">
        <span className="neu-toggle__thumb" />
      </span>
    </button>
  );
}
