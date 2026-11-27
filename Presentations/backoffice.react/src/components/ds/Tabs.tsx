import { useRef, type KeyboardEvent, type ReactNode } from 'react';

export interface TabItem {
  id: string;
  label: string;
  content: ReactNode;
}

export interface TabsProps {
  items: TabItem[];
  activeId: string;
  onChange: (id: string) => void;
  label: string;
}

/**
 * skill: progress-indicators
 * Segmented control with roving tabindex and arrow-key navigation, per the ARIA
 * tabs pattern.
 */
export function Tabs({ items, activeId, onChange, label }: TabsProps) {
  const listRef = useRef<HTMLDivElement>(null);

  const onKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    const index = items.findIndex((item) => item.id === activeId);
    if (index < 0) return;
    const forward = event.key === 'ArrowRight' || event.key === 'ArrowDown';
    const backward = event.key === 'ArrowLeft' || event.key === 'ArrowUp';
    if (!forward && !backward) return;
    event.preventDefault();
    const next = (index + (forward ? 1 : -1) + items.length) % items.length;
    onChange(items[next]!.id);
    listRef.current?.querySelectorAll<HTMLButtonElement>('[role="tab"]')[next]?.focus();
  };

  const active = items.find((item) => item.id === activeId) ?? items[0];

  return (
    <div>
      <div className="ds-tabs" role="tablist" aria-label={label} ref={listRef} onKeyDown={onKeyDown}>
        {items.map((item) => (
          <button
            key={item.id}
            type="button"
            role="tab"
            id={`tab-${item.id}`}
            className="ds-tab"
            aria-selected={item.id === active?.id}
            aria-controls={`panel-${item.id}`}
            tabIndex={item.id === active?.id ? 0 : -1}
            onClick={() => onChange(item.id)}
          >
            {item.label}
          </button>
        ))}
      </div>
      {active && (
        <div role="tabpanel" id={`panel-${active.id}`} aria-labelledby={`tab-${active.id}`} style={{ marginTop: 'var(--ds-space-4)' }}>
          {active.content}
        </div>
      )}
    </div>
  );
}
