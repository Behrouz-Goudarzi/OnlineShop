// skill: glass-neumorphism
// Round or rounded-square glass icon button. The accessible name is mandatory: it is used
// as aria-label and as the native tooltip, so an icon is never announced as "button".
import type { ButtonHTMLAttributes, ReactNode } from 'react';
import { useRipple } from '../../hooks/useRipple';
import styles from './GlassIconButton.module.css';

export type GlassIconButtonShape = 'circle' | 'square';
export type GlassIconButtonSize = 'sm' | 'md' | 'lg';

export interface GlassIconButtonProps
  extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'type' | 'children' | 'aria-label'> {
  /** Accessible name and tooltip text. Required. */
  label: string;
  icon: ReactNode;
  shape?: GlassIconButtonShape;
  size?: GlassIconButtonSize;
  /** Toggled state, e.g. saved to wishlist. */
  active?: boolean;
  type?: 'button' | 'submit' | 'reset';
}

export function GlassIconButton({
  label,
  icon,
  shape = 'circle',
  size = 'md',
  active = false,
  className,
  type = 'button',
  disabled,
  onClick,
  onPointerDown,
  ...rest
}: GlassIconButtonProps) {
  const { ref, trigger } = useRipple<HTMLButtonElement>();

  const classes = [styles.root, styles[shape], styles[size], active ? styles.active : '', className ?? '']
    .filter(Boolean)
    .join(' ');

  return (
    <button
      {...rest}
      ref={ref}
      type={type}
      className={classes}
      aria-label={label}
      title={label}
      aria-pressed={active || undefined}
      disabled={disabled}
      onPointerDown={(event) => {
        trigger(event);
        onPointerDown?.(event);
      }}
      onClick={(event) => {
        if (event.detail === 0) trigger();
        onClick?.(event);
      }}
    >
      <span className={styles.icon} aria-hidden="true">
        {icon}
      </span>
    </button>
  );
}
