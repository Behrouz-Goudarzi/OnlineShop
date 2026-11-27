// skill: glass-select + custom-components
// Combobox + listbox over a dense glass panel. Focus stays on the trigger (or on the
// filter field for long lists) and the active option is announced through
// aria-activedescendant. Everything is local: no request leaves this component.
import { useEffect, useId, useMemo, useRef, useState, type KeyboardEvent as ReactKeyboardEvent, type UIEvent } from 'react';
import { createPortal } from 'react-dom';
import {
  autoUpdate,
  flip,
  offset,
  shift,
  size,
  useClick,
  useDismiss,
  useFloating,
  useInteractions,
  useListNavigation,
  useTypeahead
} from '@floating-ui/react';
import { Icon } from '../../icons/Icon';
import { cn } from '../../lib/cn';

export interface SelectOption {
  value: string;
  label: string;
}

interface GlassSelectProps {
  label: string;
  options: SelectOption[];
  value: string;
  onChange: (value: string) => void;
  placeholder?: string;
  className?: string;
}

/** Lists longer than this get a filter field instead of type-ahead on the trigger. */
const FILTER_THRESHOLD = 8;
/** Rows rendered per batch; the next batch appends when the list nears its end. */
const CHUNK = 50;

/**
 * Persian-aware comparison key: Arabic yeh and kaf fold to their Persian forms, the
 * zero-width non-joiner is dropped, and the result is trimmed and lower-cased.
 */
export function normalizeSearch(value: string): string {
  return value
    .replace(/\u064a/g, '\u06cc')
    .replace(/\u0643/g, '\u06a9')
    .replace(/\u200c/g, '')
    .trim()
    .toLowerCase();
}

export function GlassSelect({ label, options, value, onChange, placeholder = 'انتخاب کنید', className }: GlassSelectProps) {
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState<number | null>(null);
  const [query, setQuery] = useState('');
  const [limit, setLimit] = useState(CHUNK);
  const listRef = useRef<Array<HTMLElement | null>>([]);
  const labelsRef = useRef<Array<string | null>>([]);
  const searchRef = useRef<HTMLInputElement | null>(null);
  const triggerRef = useRef<HTMLButtonElement | null>(null);
  // The panel unmounts on close, which would drop focus to <body>; this flag asks the
  // effect below to hand focus back to the trigger once the panel is gone.
  const restoreFocus = useRef(false);
  const id = useId();

  const filterable = options.length > FILTER_THRESHOLD;

  const filtered = useMemo(() => {
    if (!filterable) return options;
    const needle = normalizeSearch(query);
    if (!needle) return options;
    return options.filter((option) => normalizeSearch(option.label).includes(needle));
  }, [filterable, options, query]);

  const visible = filtered.slice(0, limit);
  // Type-ahead matches on the visible labels, so the ref mirrors what is rendered.
  labelsRef.current = visible.map((option) => option.label);

  const { refs, floatingStyles, context } = useFloating({
    open,
    onOpenChange: setOpen,
    placement: 'bottom-start',
    whileElementsMounted: autoUpdate,
    middleware: [
      offset(6),
      flip({ padding: 8 }),
      shift({ padding: 8 }),
      size({
        padding: 8,
        apply({ rects, elements }) {
          // A dropdown reads as part of its field, so it takes the field's width.
          elements.floating.style.width = rects.reference.width + 'px';
          elements.floating.style.maxHeight = Math.min(320, window.innerHeight - rects.reference.height - 24) + 'px';
        }
      })
    ]
  });

  const { getReferenceProps, getFloatingProps, getItemProps } = useInteractions([
    useClick(context),
    useDismiss(context),
    useListNavigation(context, { listRef, activeIndex: active, onNavigate: setActive, loop: true }),
    useTypeahead(context, {
      listRef: labelsRef,
      activeIndex: active,
      enabled: open && !filterable,
      onMatch(index) {
        setActive(index);
      }
    })
  ]);

  // A fresh open starts from the selected row with no filter.
  useEffect(() => {
    if (!open) {
      setQuery('');
      setLimit(CHUNK);
      return;
    }
    const index = filtered.findIndex((option) => option.value === value);
    setActive(index >= 0 ? index : 0);
    // `filtered` is left out on purpose: the query effect below owns the reset while typing.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, value]);

  // Typing narrows the list, so the highlight goes back to the top of the new result.
  useEffect(() => {
    if (!open) return;
    setActive(0);
    setLimit(CHUNK);
  }, [query, open]);

  useEffect(() => {
    if (open && filterable) searchRef.current?.focus();
  }, [open, filterable]);

  useEffect(() => {
    if (open || !restoreFocus.current) return;
    restoreFocus.current = false;
    triggerRef.current?.focus();
  }, [open]);

  function onListScroll(event: UIEvent<HTMLUListElement>) {
    const element = event.currentTarget;
    if (limit >= filtered.length) return;
    if (element.scrollTop + element.clientHeight >= element.scrollHeight - 40) {
      setLimit((current) => Math.min(current + CHUNK, filtered.length));
    }
  }

  const current = options.find((option) => option.value === value);
  const activeId = open && active !== null ? id + '-opt-' + active : undefined;
  // Captured so the Escape handler below can run the dismiss handler first, then record
  // that focus belongs back on the trigger.
  const floatingProps = getFloatingProps();
  const floatingOnKeyDown = floatingProps.onKeyDown as
    | ((event: ReactKeyboardEvent<HTMLDivElement>) => void)
    | undefined;

  return (
    <div className={cn('grid gap-2', className)}>
      <span id={id + '-label'} className="text-sm text-ink">
        {label}
      </span>
      <button
        ref={(node) => {
          triggerRef.current = node;
          refs.setReference(node);
        }}
        type="button"
        aria-labelledby={id + '-label'}
        aria-expanded={open}
        aria-haspopup="listbox"
        aria-controls={open ? id + '-list' : undefined}
        aria-activedescendant={activeId}
        className={cn(
          'flex min-h-12 w-full items-center justify-between gap-2 rounded-control border border-control bg-surface px-4 text-start text-ink',
          'transition-colors duration-150 hover:bg-primary/10 motion-reduce:transition-none'
        )}
        {...getReferenceProps()}
      >
        <span className={current ? 'text-ink' : 'text-muted'}>{current?.label ?? placeholder}</span>
        <Icon
          name="ChevronDown"
          size={20}
          className={cn('shrink-0 transition-transform duration-150 motion-reduce:transition-none', open && 'rotate-180')}
        />
      </button>

      {/* D5: the panel lives on <body> so cards and the header can never paint over it. */}
      {open ? createPortal(
        <div
          ref={refs.setFloating}
          style={{ ...floatingStyles, zIndex: 100 }}
          className="glass-dense z-50 flex flex-col overflow-hidden rounded-control p-1"
          {...floatingProps}
          onKeyDown={(event) => {
            floatingOnKeyDown?.(event);
            if (event.key === 'Escape') restoreFocus.current = true;
          }}
        >
          {filterable ? (
            <div className="relative p-1">
              <Icon
                name="Search"
                size={16}
                className="pointer-events-none absolute start-3 top-1/2 -translate-y-1/2 text-muted"
              />
              <input
                ref={searchRef}
                type="text"
                value={query}
                onChange={(event) => setQuery(event.target.value)}
                onKeyDown={(event) => {
                  // The filter field holds focus while it is open, so it owns the arrow
                  // and Enter keys that useListNavigation would otherwise get on the trigger.
                  if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
                    event.preventDefault();
                    if (visible.length === 0) return;
                    const current = active ?? -1;
                    const next =
                      event.key === 'ArrowDown'
                        ? (current + 1) % visible.length
                        : (current - 1 + visible.length) % visible.length;
                    setActive(next);
                    if (next >= limit) setLimit(Math.min(next + CHUNK, filtered.length));
                    return;
                  }
                  if (event.key === 'Enter') {
                    event.preventDefault();
                    const option = visible[active ?? 0];
                    if (!option) return;
                    restoreFocus.current = true;
                    onChange(option.value);
                    setOpen(false);
                  }
                }}
                placeholder="جست‌وجو…"
                aria-label={'جست‌وجو در ' + label}
                aria-controls={id + '-list'}
                aria-activedescendant={activeId}
                className="min-h-10 w-full rounded-control border border-control bg-surface pe-3 ps-9 text-sm text-ink"
              />
            </div>
          ) : null}

          <ul
            id={id + '-list'}
            role="listbox"
            aria-labelledby={id + '-label'}
            onScroll={onListScroll}
            className="glass-scrollbar min-h-0 flex-1 overflow-auto"
          >
            {visible.length === 0 ? <li className="px-3 py-2 text-sm text-muted">نتیجه‌ای پیدا نشد.</li> : null}
            {visible.map((option, index) => (
              <li
                key={option.value}
                id={id + '-opt-' + index}
                ref={(node) => {
                  listRef.current[index] = node;
                }}
                role="option"
                aria-selected={option.value === value}
                className={cn(
                  'flex min-h-12 cursor-pointer items-center justify-between gap-2 rounded-control px-3 text-sm text-ink',
                  active === index && 'bg-primary/12',
                  option.value === value && 'font-semibold text-primary'
                )}
                {...getItemProps({
                  onClick() {
                    restoreFocus.current = true;
                    onChange(option.value);
                    setOpen(false);
                  }
                })}
              >
                {option.label}
                {option.value === value ? <Icon name="Check" size={16} /> : null}
              </li>
            ))}
          </ul>
        </div>,
        document.body
      ) : null}
    </div>
  );
}
