// skill: category-chips + hidden-scrollbar
// A snapping row that never clips a label: when it overflows, a "more" chip opens the full
// list. The active chip carries aria-pressed, not just a colour.
import { useCallback, useEffect, useRef, useState } from 'react';
import { cn } from '../../lib/cn';

export interface ChipItem {
  id: string;
  label: string;
}

interface CategoryChipsProps {
  items: ChipItem[];
  selectedId: string;
  onSelect: (id: string) => void;
  onMore?: () => void;
  label?: string;
}

const chip =
  'min-h-12 whitespace-nowrap rounded-full px-4 text-sm transition-colors duration-150 motion-reduce:transition-none focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary focus-visible:ring-offset-2 focus-visible:ring-offset-bg';

export function CategoryChips({ items, selectedId, onSelect, onMore, label = 'دسته‌ها' }: CategoryChipsProps) {
  const row = useRef<HTMLUListElement>(null);
  const [overflow, setOverflow] = useState(false);

  const measure = useCallback(() => {
    const element = row.current;
    if (!element) return;
    setOverflow(element.scrollWidth > element.clientWidth + 4);
  }, []);

  useEffect(() => {
    const element = row.current;
    if (!element) return;
    measure();
    const observer = new ResizeObserver(measure);
    observer.observe(element);
    return () => observer.disconnect();
  }, [measure, items.length]);

  return (
    <div className="relative">
      <ul ref={row} aria-label={label} className="scrollbar-none flex snap-x snap-mandatory gap-2 overflow-x-auto px-1 py-2">
        <li className="snap-start">
          <button
            type="button"
            aria-pressed={selectedId === ''}
            onClick={() => onSelect('')}
            className={cn(chip, selectedId === '' ? 'bg-primary text-on-primary' : 'neu-raised bg-surface text-ink hover:border-primary')}
          >
            همه
          </button>
        </li>
        {items.map((item) => (
          <li key={item.id} className="snap-start">
            <button
              type="button"
              aria-pressed={selectedId === item.id}
              onClick={() => onSelect(item.id)}
              className={cn(chip, selectedId === item.id ? 'bg-primary text-on-primary' : 'neu-raised bg-surface text-ink hover:border-primary')}
            >
              {item.label}
            </button>
          </li>
        ))}
        {overflow && onMore ? (
          <li className="snap-start">
            <button
              type="button"
              onClick={onMore}
              className={cn(chip, 'border border-control bg-surface-muted text-ink hover:border-primary')}
            >
              بیشتر
            </button>
          </li>
        ) : null}
      </ul>
      <span
        aria-hidden="true"
        className={cn(
          'pointer-events-none absolute inset-y-0 end-0 w-10 bg-gradient-to-l from-bg to-transparent transition-opacity duration-200 motion-reduce:transition-none',
          overflow ? 'opacity-100' : 'opacity-0'
        )}
      />
    </div>
  );
}
