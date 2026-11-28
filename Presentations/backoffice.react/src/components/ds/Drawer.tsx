import { useEffect, useRef, type ReactNode } from 'react';
import { X } from 'lucide-react';
import { IconButton } from './IconButton';

export interface DrawerProps {
  open: boolean;
  title: string;
  onClose: () => void;
  children: ReactNode;
  footer?: ReactNode;
}

/**
 * skill: page-transitions / popovers
 * A glass side panel for a quick task that should not lose the list behind it. Escape
 * closes it and focus returns to the trigger.
 */
export function Drawer({ open, title, onClose, children, footer }: DrawerProps) {
  const panelRef = useRef<HTMLDivElement>(null);
  const previouslyFocused = useRef<Element | null>(null);

  useEffect(() => {
    if (!open) return;
    previouslyFocused.current = document.activeElement;
    panelRef.current?.querySelector<HTMLElement>('button, [href], input, select, textarea')?.focus();
    const onKeyDown = (event: globalThis.KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.stopPropagation();
        onClose();
      }
    };
    document.addEventListener('keydown', onKeyDown);
    return () => {
      document.removeEventListener('keydown', onKeyDown);
      if (previouslyFocused.current instanceof HTMLElement) previouslyFocused.current.focus();
    };
  }, [open, onClose]);

  if (!open) return null;

  return (
    <>
      <div className="ds-overlay" aria-hidden="true" onClick={onClose} />
      <div className="ds-drawer" role="dialog" aria-modal="true" aria-label={title} ref={panelRef}>
        <header style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 'var(--ds-space-3)', marginBottom: 'var(--ds-space-4)' }}>
          <h2 className="ds-card__title" style={{ margin: 0 }}>{title}</h2>
          <IconButton label="بستن" icon={<X size={18} aria-hidden="true" />} onClick={onClose} />
        </header>
        {children}
        {footer && (
          <footer style={{ display: 'flex', justifyContent: 'flex-end', gap: 'var(--ds-space-2)', marginTop: 'var(--ds-space-5)' }}>
            {footer}
          </footer>
        )}
      </div>
    </>
  );
}
