import type { ReactNode } from 'react';
import { PackageOpen } from 'lucide-react';

export interface EmptyStateProps {
  title: string;
  description?: ReactNode;
  /** Exactly one action; an empty screen offers the single next step. */
  action?: ReactNode;
  icon?: ReactNode;
}

/** skill: onboarding — an empty state names what is missing and offers one clear button. */
export function EmptyState({ title, description, action, icon }: EmptyStateProps) {
  return (
    <div className="ds-empty">
      {icon ?? <PackageOpen size={28} aria-hidden="true" />}
      <p className="ds-empty__title">{title}</p>
      {description && <p>{description}</p>}
      {action}
    </div>
  );
}
