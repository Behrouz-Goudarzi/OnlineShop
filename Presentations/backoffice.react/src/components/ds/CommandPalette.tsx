import { useEffect, useMemo, useRef, useState, type KeyboardEvent } from 'react';
import { Search } from 'lucide-react';

export interface CommandItem {
  id: string;
  label: string;
  group?: string;
  hint?: string;
  /** Extra words that also match the query, such as a page path or an English name. */
  keywords?: string[];
  run: () => void;
}

export interface CommandPaletteProps {
  open: boolean;
  commands: CommandItem[];
  onClose: () => void;
  placeholder?: string;
  emptyText?: string;
}

/**
 * skill: popovers / onboarding
 * Ctrl+K destination and action finder. Everything is reachable from the keyboard:
 * arrows move the highlight, Enter opens it, Escape closes and returns focus.
 */
export function CommandPalette({
  open,
  commands,
  onClose,
  placeholder = 'جستجوی بخش، سفارش یا محصول…',
  emptyText = 'چیزی پیدا نشد.'
}: CommandPaletteProps) {
  const [query, setQuery] = useState('');
  const [active, setActive] = useState(0);
  const inputRef = useRef<HTMLInputElement>(null);
  const previouslyFocused = useRef<Element | null>(null);
  const listRef = useRef<HTMLUListElement>(null);

  const filtered = useMemo(() => {
    const needle = query.trim().toLowerCase();
    if (!needle) return commands;
    return commands.filter((command) => {
      const haystack = [command.label, command.group, command.hint, ...(command.keywords ?? [])]
        .filter(Boolean)
        .join(' ')
        .toLowerCase();
      return haystack.includes(needle);
    });
  }, [commands, query]);

  useEffect(() => {
    if (!open) return;
    setQuery('');
    setActive(0);
    previouslyFocused.current = document.activeElement;
    inputRef.current?.focus();
    return () => {
      if (previouslyFocused.current instanceof HTMLElement) previouslyFocused.current.focus();
    };
  }, [open]);

  useEffect(() => {
    if (active >= filtered.length) setActive(0);
  }, [filtered.length, active]);

  if (!open) return null;

  const runAt = (index: number) => {
    const command = filtered[index];
    if (!command) return;
    onClose();
    command.run();
  };

  const onKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key === 'ArrowDown') {
      event.preventDefault();
      setActive((current) => (filtered.length ? (current + 1) % filtered.length : 0));
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      setActive((current) => (filtered.length ? (current - 1 + filtered.length) % filtered.length : 0));
    } else if (event.key === 'Enter') {
      event.preventDefault();
      runAt(active);
    } else if (event.key === 'Escape') {
      event.preventDefault();
      onClose();
    }
  };

  return (
    <>
      <div className="ds-overlay" aria-hidden="true" onClick={onClose} />
      <div className="ds-cmdk" role="dialog" aria-modal="true" aria-label="جستجوی سریع">
        <div className="ds-cmdk__search">
          <Search size={18} aria-hidden="true" />
          <input
            ref={inputRef}
            className="ds-cmdk__input"
            type="search"
            role="combobox"
            aria-expanded="true"
            aria-controls="ds-cmdk-list"
            aria-activedescendant={filtered[active] ? `ds-cmdk-item-${filtered[active].id}` : undefined}
            placeholder={placeholder}
            value={query}
            onChange={(event) => { setQuery(event.target.value); setActive(0); }}
            onKeyDown={onKeyDown}
          />
        </div>
        <ul className="ds-cmdk__list" id="ds-cmdk-list" ref={listRef} role="listbox" aria-label="دستورها">
          {filtered.length === 0 && <li className="ds-cmdk__empty">{emptyText}</li>}
          {filtered.map((command, index) => (
            <li key={command.id} role="presentation">
              {command.group && (index === 0 || filtered[index - 1].group !== command.group) && (
                <p className="ds-cmdk__group">{command.group}</p>
              )}
              <div
                id={`ds-cmdk-item-${command.id}`}
                role="option"
                aria-selected={index === active}
                data-active={index === active}
                className="ds-cmdk__item"
                onMouseEnter={() => setActive(index)}
                onMouseDown={(event) => event.preventDefault()}
                onClick={() => runAt(index)}
              >
                <span>{command.label}</span>
                {command.hint && <span className="ds-cmdk__hint">{command.hint}</span>}
              </div>
            </li>
          ))}
        </ul>
      </div>
    </>
  );
}
