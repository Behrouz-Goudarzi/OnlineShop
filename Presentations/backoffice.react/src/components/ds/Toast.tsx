import type { ReactNode } from 'react';
import { CircleAlert, CircleCheck, Info, X } from 'lucide-react';

export type ToastTone = 'success' | 'error' | 'info';

export interface ToastProps {
  message: string;
  tone?: ToastTone;
  onDismiss?: () => void;
}

/** skill: popovers — one toast item. It never covers the primary action. */
export function Toast({ message, tone = 'info', onDismiss }: ToastProps) {
  const Icon = tone === 'success' ? CircleCheck : tone === 'error' ? CircleAlert : Info;
  return (
    <div className={`ds-toast ds-toast--${tone}`} role={tone === 'error' ? 'alert' : 'status'}>
      <Icon aria-hidden="true" />
      <span>{message}</span>
      {onDismiss && (
        <button type="button" className="ds-toast__close" onClick={onDismiss} aria-label="بستن پیام">
          <X size={16} aria-hidden="true" />
        </button>
      )}
    </div>
  );
}

/** The glass stack a toast renders into. One region, polite announcements. */
export function ToastRegion({ children }: { children: ReactNode }) {
  return (
    <div className="ds-toast-region" aria-live="polite" aria-atomic="false">
      {children}
    </div>
  );
}
