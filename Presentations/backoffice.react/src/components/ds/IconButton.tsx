import type { ButtonHTMLAttributes, ReactNode } from 'react';

export interface IconButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  /** Required: an icon-only control has no visible text for screen readers. */
  label: string;
  icon: ReactNode;
}

/**
 * skill: button-system
 * Icon-only control. Always 48x48 so it stays a valid touch target, and always
 * carries an accessible name.
 */
export function IconButton({ label, icon, type = 'button', className, ...rest }: IconButtonProps) {
  return (
    <button
      {...rest}
      type={type}
      className={['ds-icon-btn', className].filter(Boolean).join(' ')}
      aria-label={label}
      title={rest.title ?? label}
    >
      {icon}
    </button>
  );
}
