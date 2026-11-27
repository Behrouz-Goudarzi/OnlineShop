// skill: button-system
// One primary action per screen, labels describe the outcome, every state designed,
// and a 48x48px minimum target (36/44/56 sizes grow to 48 on touch). Loading keeps the
// button focusable and sets aria-busy. Styling lives in Button.module.css.
import type { ButtonHTMLAttributes, ReactNode } from 'react';
import { useRipple } from '../../hooks/useRipple';
import styles from './Button.module.css';

/** `primary`/`secondary`/`destructive` are legacy aliases kept for existing callers. */
export type ButtonVariant =
  | 'solid'
  | 'outline'
  | 'glass'
  | 'ghost'
  | 'primary'
  | 'secondary'
  | 'destructive'
  | 'danger';

export type ButtonSize = 'sm' | 'md' | 'lg';

export interface ButtonProps extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'type'> {
  variant?: ButtonVariant;
  size?: ButtonSize;
  loading?: boolean;
  /** Full-width action, usually the single primary action of a screen. */
  block?: boolean;
  icon?: ReactNode;
  type?: 'button' | 'submit' | 'reset';
}

interface NormalizedVariant {
  shape: 'solid' | 'outline' | 'glass' | 'ghost';
  danger: boolean;
}

function normalizeVariant(variant: ButtonVariant): NormalizedVariant {
  switch (variant) {
    case 'primary':
      return { shape: 'solid', danger: false };
    case 'secondary':
      return { shape: 'outline', danger: false };
    case 'destructive':
    case 'danger':
      return { shape: 'solid', danger: true };
    default:
      return { shape: variant, danger: false };
  }
}

export function Button({
  variant = 'solid',
  size = 'md',
  loading = false,
  block = false,
  icon,
  children,
  disabled,
  className,
  type = 'button',
  onClick,
  onPointerDown,
  ...rest
}: ButtonProps) {
  const { ref, trigger } = useRipple<HTMLButtonElement>();
  const { shape, danger } = normalizeVariant(variant);

  const classes = [
    styles.root,
    styles[shape],
    danger ? styles.solidDanger : '',
    styles[size],
    block ? styles.block : '',
    loading ? styles.loading : '',
    className ?? '',
  ]
    .filter(Boolean)
    .join(' ');

  return (
    <button
      {...rest}
      ref={ref}
      type={type}
      className={classes}
      disabled={disabled || loading}
      aria-busy={loading || undefined}
      onPointerDown={(event) => {
        trigger(event);
        onPointerDown?.(event);
      }}
      onClick={(event) => {
        // Keyboard activation reports detail 0; ripple from the centre in that case.
        if (event.detail === 0) trigger();
        onClick?.(event);
      }}
    >
      {loading ? (
        <span className={styles.spinner} aria-hidden="true" />
      ) : icon ? (
        <span className={styles.icon} aria-hidden="true">
          {icon}
        </span>
      ) : null}
      <span className={styles.label}>{children}</span>
    </button>
  );
}
