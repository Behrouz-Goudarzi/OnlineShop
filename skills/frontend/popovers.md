# Popovers

Group: Overlays · Platforms: all · Depends on: button-system

## Purpose

Eight small overlays that show a little information or a few actions without
leaving the page. All of them share one behaviour contract so the user never has
to guess how to close something.

## Rules

1. **Use the native `popover` attribute** where possible: it gives light dismiss,
   Escape, focus handling and top-layer stacking for free. Fall back to a
   controlled div only where you must.
2. **Anchor to the trigger.** Position with CSS anchor positioning or a small
   offset calculation; never centre a dropdown in the viewport.
3. **Escape and outside tap always close.** No overlay that traps the user.
4. **Return focus to the trigger** on close.
5. **One job per overlay.** A tooltip never contains a button; a context menu
   never contains a form.
6. **Touch alternatives are mandatory.** Hover card → tap opens the same card;
   context menu → a visible "⋯" button opens the same menu.
7. **Max width 320px**, 24px padding, 8px inner gaps, 12px radius.
8. **Never cover the trigger** and never open off-screen: flip on the inline
   axis when there is no room.

## The eight patterns

| Pattern | Use for | Key detail |
| --- | --- | --- |
| Tooltip | Short hint on an icon | `role="tooltip"`, shows on hover and focus, hides after 400ms |
| Dropdown | Pick one option | `role="listbox"` or a menu of buttons; arrow keys move |
| Context menu | Actions on a row (long-press) | Long-press on touch, right-click on desktop, "⋯" fallback |
| Info card | Explain a setting | Title + 2 lines + optional "بیشتر" link |
| Date picker | Bookings | Month grid, keyboard arrows, today marked, min/max disabled |
| Reactions bar | Quick chat replies | 5 emoji max, 48px each, closes after one pick |
| Hover card | Preview a profile or product | 250ms open delay, 150ms close delay, tap opens on touch |
| Share popover | Share a product | Native `navigator.share` first, copy link as fallback |

## Do / Don't

| Do | Don't |
| --- | --- |
| `<div popover>` + `popovertarget` | Custom overlay with no Escape handling |
| Tooltip with 4–6 words | Tooltip containing a paragraph and a button |
| Context menu with 48px rows | 28px rows that need a mouse |
| Hover card that also opens on tap | Hover card that is the only way to see the info |
| Date picker that flips above the field | Picker that opens off the bottom of the screen |
| Focus returns to the trigger | Focus lost to `<body>` after closing |

## Copy-ready snippet

```tsx
// skill: popovers
import { useEffect, useId, useRef, useState } from 'react';

export function Menu({ label, items }: { label: string; items: { id: string; label: string; onSelect: () => void }[] }) {
  const id = useId();
  const [open, setOpen] = useState(false);
  const triggerRef = useRef<HTMLButtonElement | null>(null);

  useEffect(() => {
    if (!open) return;
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setOpen(false);
        triggerRef.current?.focus();
      }
    };
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [open]);

  return (
    <div className="menu-anchor">
      <button
        ref={triggerRef}
        type="button"
        className="btn btn-icon"
        aria-haspopup="menu"
        aria-expanded={open}
        aria-controls={id}
        aria-label={label}
        onClick={() => setOpen((value) => !value)}
      >
        ⋯
      </button>
      {open ? (
        <div id={id} role="menu" className="menu" onBlur={(event) => { if (!event.currentTarget.contains(event.relatedTarget as Node)) setOpen(false); }}>
          {items.map((item) => (
            <button
              key={item.id}
              type="button"
              role="menuitem"
              onClick={() => {
                item.onSelect();
                setOpen(false);
                triggerRef.current?.focus();
              }}
            >
              {item.label}
            </button>
          ))}
        </div>
      ) : null}
    </div>
  );
}

export function Tooltip({ text, children }: { text: string; children: React.ReactNode }) {
  const id = useId();
  return (
    <span className="tooltip-anchor" aria-describedby={id}>
      {children}
      <span role="tooltip" id={id} className="tooltip">{text}</span>
    </span>
  );
}
```

```css
.menu-anchor,
.tooltip-anchor {
  position: relative;
  display: inline-flex;
}

.menu {
  position: absolute;
  inset-inline-end: 0;
  top: calc(100% + 8px);
  z-index: 50;
  min-width: 200px;
  max-width: 320px;
  padding: 8px;
  border: 1px solid var(--border);
  border-radius: 12px;
  background: var(--surface);
  box-shadow: 0 12px 32px rgb(0 0 0 / 12%);
}

.menu button {
  display: flex;
  align-items: center;
  width: 100%;
  min-height: 48px;
  padding-inline: 12px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--text);
  font: inherit;
  text-align: start;
  cursor: pointer;
}

.menu button:hover,
.menu button:focus-visible {
  background: var(--surface-muted);
  outline: none;
}

.tooltip {
  position: absolute;
  inset-inline-start: 50%;
  bottom: calc(100% + 8px);
  transform: translateX(-50%);
  max-width: 240px;
  padding: 8px 12px;
  border-radius: 8px;
  background: var(--text);
  color: var(--surface);
  font-size: 13px;
  opacity: 0;
  pointer-events: none;
  transition: opacity 150ms ease 400ms;
}

.tooltip-anchor:hover .tooltip,
.tooltip-anchor:focus-within .tooltip {
  opacity: 1;
}
```

## Checklist

- [ ] Native `popover` used where the browser supports it.
- [ ] Overlay is anchored to its trigger and flips when space runs out.
- [ ] Escape and outside tap close it; focus returns to the trigger.
- [ ] One job per overlay.
- [ ] Hover-only patterns have a tap or "⋯" alternative.
- [ ] Max width 320px, 24px padding, 12px radius, 48px rows.
- [ ] Tooltip is `role="tooltip"` and reachable by keyboard focus.
