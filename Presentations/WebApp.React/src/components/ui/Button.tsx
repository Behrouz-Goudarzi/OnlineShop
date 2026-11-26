// skill: button-system
// One primary action per screen, labels describe the outcome, every state designed,
// and a 48x48px minimum target. Loading keeps the button focusable and sets aria-busy.
import type { ButtonHTMLAttributes, ReactNode } from 'react';

export type ButtonVariant = 'primary' | 'secondary' | 'ghost' | 'destructive';

export interface ButtonProps extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'type'> {
  variant?: ButtonVariant;
  loading?: boolean;
  block?: boolean;
  icon?: ReactNode;
  type?: 'button' | 'submit' | 'reset';
}

export function Button({
  variant = 'primary',
  loading = false,
  block = false,
  icon,
  children,
  disabled,
  className = '',
  type = 'button',
  ...rest
}: ButtonProps) {
  return (
    <button
      type={type}
      className={`button button-${variant}${block ? ' full-width' : ''}${loading ? ' is-loading' : ''} ${className}`.trim()}
      disabled={disabled || loading}
      aria-busy={loading || undefined}
      {...rest}
    >
      {loading ? (
        <span className="button-spinner" aria-hidden="true" />
      ) : icon ? (
        <span className="button-icon" aria-hidden="true">{icon}</span>
      ) : null}
      <span className="button-label">{children}</span>
    </button>
  );
}
