import { useState } from 'react';
import { Bookmark, X } from 'lucide-react';
import type { SavedView } from '../../lib/savedViews';

export interface SavedViewsProps<T> {
  views: SavedView<T>[];
  activeName?: string | null;
  onApply: (view: SavedView<T>) => void;
  onSave: (name: string) => void;
  onRemove: (name: string) => void;
  label?: string;
}

/**
 * skill: onboarding / progress-indicators
 * A saved view is a named filter set. Chips switch between them; the last chip records the
 * current one. Kept small on purpose so it can sit next to a search box.
 */
export function SavedViews<T>({ views, activeName, onApply, onSave, onRemove, label = 'نمای ذخیره‌شده' }: SavedViewsProps<T>) {
  const [naming, setNaming] = useState(false);
  const [name, setName] = useState('');

  const commit = () => {
    onSave(name);
    setName('');
    setNaming(false);
  };

  return (
    <div style={{ display: 'flex', gap: 'var(--ds-space-1)', flexWrap: 'wrap', alignItems: 'center' }} aria-label={label}>
      {views.map((view) => (
        <span key={view.name} style={{ display: 'inline-flex', alignItems: 'center' }}>
          <button
            type="button"
            className="ds-chip"
            aria-pressed={activeName === view.name}
            onClick={() => onApply(view)}
          >
            <Bookmark size={13} aria-hidden="true" /> {view.name}
          </button>
          <button
            type="button"
            className="ds-toast__close"
            aria-label={`حذف نمای ${view.name}`}
            onClick={() => onRemove(view.name)}
          >
            <X size={12} aria-hidden="true" />
          </button>
        </span>
      ))}

      {naming ? (
        <span style={{ display: 'inline-flex', gap: 'var(--ds-space-1)' }}>
          <input
            className="ds-input"
            style={{ minBlockSize: 36, inlineSize: '10rem' }}
            placeholder="نام نما"
            value={name}
            aria-label="نام نمای تازه"
            onChange={(event) => setName(event.target.value)}
            onKeyDown={(event) => {
              if (event.key === 'Enter') commit();
              if (event.key === 'Escape') setNaming(false);
            }}
          />
          <button type="button" className="ds-chip" onClick={commit}>ذخیره</button>
        </span>
      ) : (
        <button type="button" className="ds-chip" onClick={() => setNaming(true)}>
          <Bookmark size={13} aria-hidden="true" /> ذخیرهٔ نما
        </button>
      )}
    </div>
  );
}
