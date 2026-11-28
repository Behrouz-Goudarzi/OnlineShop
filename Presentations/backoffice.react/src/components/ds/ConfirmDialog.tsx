import { useEffect, useRef, useState } from 'react';
import { Button } from './Button';
import { TextField } from './Field';

export interface ConfirmDialogProps {
  open: boolean;
  title: string;
  description?: string;
  confirmLabel?: string;
  cancelLabel?: string;
  tone?: 'danger' | 'primary';
  loading?: boolean;
  /** When set, the user must type this exact word before the confirm button unlocks. */
  requireText?: string;
  onConfirm: () => void;
  onClose: () => void;
}

/**
 * skill: button-system / page-transitions
 * A destructive action asks before it happens. Focus starts on Cancel, Escape cancels,
 * and an optional type-to-confirm word guards an irreversible command.
 */
export function ConfirmDialog({
  open,
  title,
  description,
  confirmLabel = 'تأیید',
  cancelLabel = 'انصراف',
  tone = 'danger',
  loading,
  requireText,
  onConfirm,
  onClose
}: ConfirmDialogProps) {
  const dialogRef = useRef<HTMLDivElement>(null);
  const previouslyFocused = useRef<Element | null>(null);
  const [typed, setTyped] = useState('');

  useEffect(() => {
    if (!open) return;
    setTyped('');
    previouslyFocused.current = document.activeElement;
    // Focus the first control in the dialog, which is Cancel: the safe choice gets focus.
    dialogRef.current?.querySelector<HTMLButtonElement>('button')?.focus();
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

  const blocked = Boolean(requireText) && typed.trim() !== requireText;

  return (
    <>
      <div className="ds-overlay" aria-hidden="true" onClick={onClose} />
      <div className="ds-modal" role="alertdialog" aria-modal="true" aria-label={title} ref={dialogRef}>
        <h2 className="ds-card__title" style={{ marginTop: 0 }}>{title}</h2>
        {description && <p>{description}</p>}
        {requireText && (
          <TextField
            label={`برای تأیید «${requireText}» را بنویسید`}
            value={typed}
            onChange={(event) => setTyped(event.target.value)}
          />
        )}
        <footer style={{ display: 'flex', justifyContent: 'flex-end', gap: 'var(--ds-space-2)', marginTop: 'var(--ds-space-5)' }}>
          <Button onClick={onClose} disabled={loading}>{cancelLabel}</Button>
          <Button
            variant={tone === 'danger' ? 'danger' : 'primary'}
            onClick={onConfirm}
            loading={loading}
            disabled={blocked}
          >
            {confirmLabel}
          </Button>
        </footer>
      </div>
    </>
  );
}
