import { useEffect, useRef, type ReactNode } from 'react';
import { X } from 'lucide-react';
import { IconButton } from './IconButton';

export interface ModalProps {
  open: boolean;
  title: string;
  onClose: () => void;
  children: ReactNode;
  footer?: ReactNode;
}

/**
 * skill: page-transitions / popovers
 * Glass modal sheet. Escape closes it, focus moves inside on open and returns to the
 * trigger on close, and the background is inert to pointer and keyboard.
 */
export function Modal({ open, title, onClose, children, footer }: ModalProps) {
  const dialogRef = useRef<HTMLDivElement>(null);
  const previouslyFocused = useRef<Element | null>(null);

  useEffect(() => {
    if (!open) return;
    previouslyFocused.current = document.activeElement;
    const node = dialogRef.current;
    node?.querySelector<HTMLElement>('button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])')?.focus();

    const onKeyDown = (event: KeyboardEvent) => {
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
      <div className="ds-modal" role="dialog" aria-modal="true" aria-label={title} ref={dialogRef}>
        <header style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 'var(--ds-space-3)', marginBottom: 'var(--ds-space-4)' }}>
          <h2 className="ds-card__title" style={{ margin: 0 }}>{title}</h2>
          <IconButton label="بستن" icon={<X size={18} aria-hidden="true" />} onClick={onClose} />
        </header>
        <div>{children}</div>
        {footer && (
          <footer style={{ display: 'flex', justifyContent: 'flex-end', gap: 'var(--ds-space-2)', marginTop: 'var(--ds-space-5)' }}>
            {footer}
          </footer>
        )}
      </div>
    </>
  );
}
