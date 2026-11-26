// skill: bottom-navigation
// Overflow destinations live in a sheet: 48px rows, focus trap, Escape and backdrop close.
import { useEffect, useRef } from 'react';
import { Link } from 'react-router-dom';

export interface SheetLink {
  to: string;
  label: string;
  icon: string;
}

export function MoreSheet({ links, onClose }: { links: SheetLink[]; onClose: () => void }) {
  const panelRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    const panel = panelRef.current;
    panel?.querySelector<HTMLElement>('a, button')?.focus();

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        onClose();
        return;
      }
      if (event.key !== 'Tab' || !panel) return;

      const focusable = Array.from(panel.querySelectorAll<HTMLElement>('a, button'));
      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (!first || !last) return;

      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };

    document.addEventListener('keydown', onKeyDown);
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    return () => {
      document.removeEventListener('keydown', onKeyDown);
      document.body.style.overflow = previousOverflow;
    };
  }, [onClose]);

  return (
    <div className="sheet-backdrop" onClick={onClose}>
      <div
        className="sheet"
        role="dialog"
        aria-modal="true"
        aria-labelledby="more-sheet-title"
        ref={panelRef}
        onClick={(event) => event.stopPropagation()}
      >
        <span className="sheet-handle" aria-hidden="true" />
        <h2 id="more-sheet-title">بیشتر</h2>
        <nav aria-label="مقصدهای بیشتر">
          {links.map((link) => (
            <Link key={link.to} to={link.to} className="sheet-item" onClick={onClose}>
              <span aria-hidden="true">{link.icon}</span>
              <span>{link.label}</span>
            </Link>
          ))}
        </nav>
        <button type="button" className="button button-secondary full-width" onClick={onClose}>
          بستن
        </button>
      </div>
    </div>
  );
}
