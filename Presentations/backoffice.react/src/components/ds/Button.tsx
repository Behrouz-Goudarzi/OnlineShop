import type { ButtonHTMLAttributes, ReactNode } from 'react';
import { Loader2 } from 'lucide-react';

export type ButtonVariant = 'primary' | 'secondary' | 'ghost' | 'danger';
export type ButtonSize = 'md' | 'sm';

export interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant;
  size?: ButtonSize;
  /** Full width. Use for the single primary action of a view. */
  block?: boolean;
  /** Shows a spinner, sets aria-busy and blocks repeated clicks. */
  loading?: boolean;
  icon?: ReactNode;
}

function classes(...values: Array<string | false | undefined>): string {
  return values.filter(Boolean).join(' ');
}

/**
 * skill: button-system
 * One component, one visual language. `type` defaults to "button" so a button placed
 * inside a form never submits by accident.
 */
export function Button({
  variant = 'secondary',
  size = 'md',
  block = false,
  loading = false,
  icon,
  className,
  children,
  disabled,
  type = 'button',
  ...rest
}: ButtonProps) {
  return (
    <button
      {...rest}
      type={type}
      className={classes('ds-btn', `ds-btn--${variant}`, size === 'sm' && 'ds-btn--sm', block && 'ds-btn--block', className)}
      disabled={disabled || loading}
      aria-busy={loading || undefined}
    >
      {loading ? <Loader2 size={18} aria-hidden="true" className="ds-spin" /> : icon}
      {children}
    </button>
  );
}
