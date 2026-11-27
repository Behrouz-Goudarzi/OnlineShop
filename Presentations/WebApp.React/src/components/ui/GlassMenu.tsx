// skill: glass-menu
// An action menu, not a select: role="menu" rows that run something. It flips and shifts
// inside the viewport, and turns into the existing bottom sheet on a narrow screen when
// the list is long enough that a floating panel would cover the trigger.
import { useEffect, useId, useMemo, useRef, useState, type KeyboardEvent as ReactKeyboardEvent, type ReactNode } from 'react';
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
  useRole
} from '@floating-ui/react';
import { Icon, type IconName } from '../../icons/Icon';
import { cn } from '../../lib/cn';

export interface MenuAction {
  id: string;
  label: string;
  icon?: IconName;
  destructive?: boolean;
  onSelect: () => void;
}

interface GlassMenuProps {
  /** Accessible name for the trigger and the panel. */
  label: string;
  actions: MenuAction[];
  /** Defaults to an overflow icon on a 48px trigger. */
  trigger?: ReactNode;
  className?: string;
}

/** Below this width a long menu becomes a bottom sheet instead of a floating panel. */
const SHEET_MAX_WIDTH = 640;
/** A menu longer than this would cover its own trigger on a phone. */
const SHEET_MIN_ITEMS = 6;
const PANEL_MIN_WIDTH = 200;

export function GlassMenu({ label, actions, trigger, className }: GlassMenuProps) {
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState<number | null>(null);
  const [narrow, setNarrow] = useState(false);
  const listRef = useRef<Array<HTMLElement | null>>([]);
  const triggerRef = useRef<HTMLButtonElement | null>(null);
  // The panel unmounts on close, which drops focus to <body>; this asks the effect
  // below to hand focus back to the trigger once the panel is gone.
  const restoreFocus = useRef(false);
  const id = useId();

  // Destructive actions always sit last, after the separator, whatever order they arrive in.
  const ordered = useMemo(
    () => [...actions.filter((action) => !action.destructive), ...actions.filter((action) => action.destructive)],
    [actions]
  );

  const asSheet = narrow && ordered.length > SHEET_MIN_ITEMS;

  useEffect(() => {
    const query = window.matchMedia('(max-width: ' + (SHEET_MAX_WIDTH - 1) + 'px)');
    const update = () => setNarrow(query.matches);
    update();
    query.addEventListener('change', update);
    return () => query.removeEventListener('change', update);
  }, []);

  const { refs, floatingStyles, context } = useFloating({
    open,
    onOpenChange: setOpen,
    placement: 'bottom-end',
    whileElementsMounted: autoUpdate,
    middleware: [
      offset(6),
      flip({ padding: 8 }),
      shift({ padding: 8 }),
      size({
        padding: 8,
        apply({ availableHeight, elements }) {
          // The 200px floor is for the panel; an icon trigger stays 48px wide.
          elements.floating.style.minWidth = PANEL_MIN_WIDTH + 'px';
          elements.floating.style.maxHeight = Math.min(320, availableHeight) + 'px';
        }
      })
    ]
  });

  const { getReferenceProps, getFloatingProps, getItemProps } = useInteractions([
    useClick(context),
    useDismiss(context, { outsidePress: !asSheet }),
    useRole(context, { role: 'menu' }),
    useListNavigation(context, { listRef, activeIndex: active, onNavigate: setActive, loop: true })
  ]);
  // Captured so the Escape handler can run the dismiss handler first, then record that
  // focus belongs back on the trigger.
  const floatingProps = getFloatingProps();
  const floatingOnKeyDown = floatingProps.onKeyDown as
    | ((event: ReactKeyboardEvent<HTMLDivElement>) => void)
    | undefined;

  useEffect(() => {
    if (!open) {
      setActive(null);
      return;
    }
    setActive(0);
    const first = window.setTimeout(() => listRef.current[0]?.focus(), 0);
    return () => window.clearTimeout(first);
  }, [open]);

  useEffect(() => {
    if (open || !restoreFocus.current) return;
    restoreFocus.current = false;
    triggerRef.current?.focus();
  }, [open]);

  function run(action: MenuAction) {
    restoreFocus.current = true;
    setOpen(false);
    action.onSelect();
  }

  function close(returnFocus = true) {
    restoreFocus.current = returnFocus;
    setOpen(false);
  }

  function onSheetKeyDown(event: ReactKeyboardEvent<HTMLDivElement>) {
    if (event.key === 'Escape') {
      event.preventDefault();
      close();
      return;
    }
    if (event.key === 'Tab') {
      close(false);
      return;
    }
    if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp' && event.key !== 'Home' && event.key !== 'End') return;
    event.preventDefault();
    const last = ordered.length - 1;
    const current = active ?? 0;
    const next =
      event.key === 'Home'
        ? 0
        : event.key === 'End'
          ? last
          : event.key === 'ArrowDown'
            ? (current + 1) % ordered.length
            : (current - 1 + ordered.length) % ordered.length;
    setActive(next);
    listRef.current[next]?.focus();
  }

  const rows = (extraProps: (index: number) => Record<string, unknown>) =>
    ordered.map((action, index) => (
      <div key={action.id}>
        {action.destructive && index > 0 && !ordered[index - 1]?.destructive ? (
          <div role="separator" className="my-1 h-px bg-line" />
        ) : null}
        <button
          ref={(node) => {
            listRef.current[index] = node;
          }}
          type="button"
          role="menuitem"
          className={cn(
            'flex min-h-12 w-full items-center gap-3 rounded-control px-3 text-start text-sm',
            'hover:bg-primary/12 focus-visible:bg-primary/12',
            // One colour class only: `.text-ink` is emitted after `.text-danger` in the
            // sheet, so listing both would let ink win on the destructive row.
            action.destructive ? 'text-danger' : 'text-ink'
          )}
          {...extraProps(index)}
        >
          {action.icon ? <Icon name={action.icon} size={20} /> : null}
          {action.label}
        </button>
      </div>
    ));

  return (
    <>
      <button
        ref={(node) => {
          triggerRef.current = node;
          refs.setReference(node);
        }}
        type="button"
        aria-label={label}
        aria-haspopup="menu"
        aria-expanded={open}
        aria-controls={open ? id + '-menu' : undefined}
        className={cn(
          'grid h-12 w-12 place-items-center rounded-control border border-control bg-surface text-ink',
          'transition-colors duration-150 hover:bg-primary/10 motion-reduce:transition-none',
          className
        )}
        {...getReferenceProps()}
      >
        {trigger ?? <Icon name="More" />}
      </button>

      {/* D5: the panel lives on <body> so cards and the header can never paint over it. */}
      {open && !asSheet ? createPortal(
        <div
          id={id + '-menu'}
          ref={refs.setFloating}
          style={{ ...floatingStyles, zIndex: 100 }}
          className="glass-dense z-50 overflow-auto rounded-control p-1"
          {...floatingProps}
          onKeyDown={(event) => {
            floatingOnKeyDown?.(event);
            if (event.key === 'Escape') restoreFocus.current = true;
          }}
        >
          {rows((index) =>
            getItemProps({
              onClick: () => run(ordered[index] as MenuAction)
            })
          )}
        </div>,
        document.body
      ) : null}

      {open && asSheet ? (
        <div className="sheet-backdrop" onClick={() => close()}>
          <div
            id={id + '-menu'}
            className="sheet"
            role="menu"
            aria-label={label}
            onClick={(event) => event.stopPropagation()}
            onKeyDown={onSheetKeyDown}
          >
            <span className="sheet-handle" aria-hidden="true" />
            {rows((index) => ({
              onClick: () => run(ordered[index] as MenuAction),
              onMouseEnter: () => setActive(index)
            }))}
            <button type="button" className="button button-secondary full-width" onClick={() => close()}>
              بستن
            </button>
          </div>
        </div>
      ) : null}
    </>
  );
}
