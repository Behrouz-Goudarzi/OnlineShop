# Button system

Group: Actions · Platforms: all · Depends on: none

## Purpose

Make the next action obvious and make every button honest about what it will do.
Four variants, six states, one target size.

## Rules

1. **One primary action per screen.** Everything else is secondary or ghost. Two
   filled buttons side by side means the screen has no priority.
2. **Labels describe the outcome.** "ساخت حساب" not "ارسال"; "ثبت نهایی سفارش"
   not "تأیید". A label the user can read as a sentence about the result.
3. **Touch targets: at least 48px tall and 48px wide.** This includes icon
   buttons and ghost buttons. Visual size may be smaller if the hit area is
   padded to 48px.
4. **Design all six states**: default, hover, pressed, loading, disabled,
   focus-visible. Missing states are the most common accessibility bug.
5. **Four variants with a fixed meaning**: primary (the one action), secondary
   (alternatives), ghost (low-priority, inline), destructive (irreversible).
6. **Loading is not disabled.** While loading, keep the button focusable, set
   `aria-busy="true"`, swap the label for a spinner plus the same label, and
   block double submits in code.
7. **Disabled buttons explain themselves.** Prefer leaving the button enabled
   and showing why on press; if you must disable it, put the reason next to it.
8. **Focus ring is never removed.** `outline: 2px solid`, `outline-offset: 2px`,
   visible against both light and dark surfaces.

## Do / Don't

| Do | Don't |
| --- | --- |
| `ساخت حساب` | `ارسال` / `Submit` |
| 48px tall, 20px horizontal padding | 32px tall pill with 8px padding |
| Spinner + "در حال ثبت…" + `aria-busy` | Button that silently does nothing while loading |
| One filled button + one outlined button | Two filled buttons competing |
| Destructive variant only for delete/cancel | Red used for a normal save |
| `:focus-visible` ring on every variant | `outline: none` |

## Copy-ready snippet

```tsx
// skill: button-system
import type { ButtonHTMLAttributes, ReactNode } from 'react';

type Variant = 'primary' | 'secondary' | 'ghost' | 'destructive';

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant;
  loading?: boolean;
  block?: boolean;
  icon?: ReactNode;
}

export function Button({ variant = 'primary', loading = false, block = false, icon, children, disabled, className = '', ...rest }: ButtonProps) {
  return (
    <button
      type="button"
      className={`btn btn-${variant}${block ? ' btn-block' : ''}${loading ? ' is-loading' : ''} ${className}`.trim()}
      disabled={disabled || loading}
      aria-busy={loading || undefined}
      {...rest}
    >
      {loading ? <span className="btn-spinner" aria-hidden="true" /> : icon ? <span className="btn-icon" aria-hidden="true">{icon}</span> : null}
      <span className="btn-label">{children}</span>
    </button>
  );
}
```

```css
.btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 48px;
  min-width: 48px;
  padding: 0 20px;
  border: 1px solid transparent;
  border-radius: 12px;
  font: inherit;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 150ms ease, border-color 150ms ease, transform 100ms ease;
}

.btn:focus-visible {
  outline: 2px solid var(--primary);
  outline-offset: 2px;
}

.btn:active:not(:disabled) {
  transform: translateY(1px);
}

.btn:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

.btn-primary {
  background: var(--primary);
  color: var(--primary-contrast);
}

.btn-primary:hover:not(:disabled) {
  background: var(--primary-strong);
}

.btn-secondary {
  background: var(--surface);
  border-color: var(--border);
  color: var(--text);
}

.btn-secondary:hover:not(:disabled) {
  border-color: var(--primary);
}

.btn-ghost {
  background: transparent;
  color: var(--primary);
}

.btn-ghost:hover:not(:disabled) {
  background: color-mix(in srgb, var(--primary) 10%, transparent);
}

.btn-destructive {
  background: transparent;
  border-color: var(--danger);
  color: var(--danger);
}

.btn-destructive:hover:not(:disabled) {
  background: color-mix(in srgb, var(--danger) 10%, transparent);
}

.btn-block {
  width: 100%;
}

.btn-spinner {
  width: 16px;
  height: 16px;
  border: 2px solid currentColor;
  border-top-color: transparent;
  border-radius: 50%;
  animation: btn-spin 700ms linear infinite;
}

@keyframes btn-spin {
  to {
    transform: rotate(360deg);
  }
}

@media (prefers-reduced-motion: reduce) {
  .btn {
    transition: none;
  }
  .btn-spinner {
    animation-duration: 2s;
  }
}
```

## Checklist

- [ ] Exactly one primary button on the screen.
- [ ] Every label states the outcome, in the product language.
- [ ] Every button is at least 48×48px, including icon buttons.
- [ ] Default, hover, pressed, loading, disabled and focus-visible all styled.
- [ ] Loading sets `aria-busy` and blocks a second submit.
- [ ] Focus ring visible on light and dark surfaces.
- [ ] Destructive variant used only for irreversible actions.
