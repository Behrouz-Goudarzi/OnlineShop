# Input fields

Group: Forms · Platforms: all · Depends on: button-system

## Purpose

Eight field patterns that keep forms short, readable and forgiving. Every field
has a persistent label, a visible focus ring, an error slot and a 48px target.

## Rules

1. **A label is never a placeholder.** Use a floating label so the label stays
   visible after typing. `placeholder=" "` is what makes the float work.
2. **48px minimum height** for the control, 48px for every icon inside it.
3. **Errors appear inline and immediately** after the field loses focus or after
   the first submit — never a summary at the top of the page only.
4. **`aria-invalid` plus `aria-describedby`** point at the error text. Colour
   alone never carries the error.
5. **`inputmode` and `autocomplete` are mandatory** on phone and password
   fields. `dir="ltr"` for email, password, code and dates inside an RTL page.
6. **Never block paste** on password, code or date fields.
7. **One question per row** on phones. Two columns only for short paired fields
   (city/postcode) above 640px.
8. **Show the requirement before the error.** A hint under the field ("۸ رقم،
   حرف بزرگ و کوچک") is cheaper than a failed submit.

## The eight patterns

| Pattern | Use for | Key detail |
| --- | --- | --- |
| Floating label | Every text field | Label shrinks to 12px and moves to the top edge |
| Password with show/hide + strength | Sign-up, change password | Toggle is a 48px button with `aria-pressed`; strength from length + classes |
| Search with live suggestions | Store search | Debounce 250ms, `role="listbox"`, arrow keys, Escape closes |
| Inline validation | Any required field | Validate on blur, re-validate on change once touched |
| One-time code | Login, verification | One box per digit, auto-advance, paste fills all, `autocomplete="one-time-code"` |
| Quantity stepper | Cart, product | 48px buttons, value in a `role="spinbutton"` or a real input |
| Tags input | Keywords, skills | Enter or comma adds, Backspace removes the last, chips have a 48px remove button |
| Date mask | Bookings, birth date | Mask the digits, keep a real `type="date"` fallback for mobile pickers |

## Do / Don't

| Do | Don't |
| --- | --- |
| Floating label that stays visible | Placeholder-only field that empties on typing |
| Error text under the field + `aria-invalid` | Red border with no message |
| `inputmode="numeric"` on the code field | `type="text"` that opens a full keyboard |
| Paste fills all six code boxes | Paste blocked "for security" |
| Strength hint before typing | Strength meter that only appears after a failed submit |
| 48px stepper buttons | 26px `+` / `−` circles |

## Copy-ready snippet

```tsx
// skill: input-fields
import { useId, useState } from 'react';

export function FloatingField({
  label, value, onChange, type = 'text', error, hint, dir, ...rest
}: {
  label: string;
  value: string;
  onChange: (next: string) => void;
  type?: string;
  error?: string | null;
  hint?: string;
  dir?: 'ltr' | 'rtl';
} & Omit<React.InputHTMLAttributes<HTMLInputElement>, 'value' | 'onChange' | 'type' | 'dir'>) {
  const id = useId();
  const describedBy = [hint ? `${id}-hint` : null, error ? `${id}-error` : null].filter(Boolean).join(' ') || undefined;

  return (
    <div className={`field${error ? ' has-error' : ''}`}>
      <input
        id={id}
        type={type}
        dir={dir}
        value={value}
        placeholder=" "
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy}
        onChange={(event) => onChange(event.target.value)}
        {...rest}
      />
      <label htmlFor={id}>{label}</label>
      {hint ? <p className="field-hint" id={`${id}-hint`}>{hint}</p> : null}
      {error ? <p className="field-error" id={`${id}-error`} role="alert">{error}</p> : null}
    </div>
  );
}

export function PasswordField({ label, value, onChange, error }: { label: string; value: string; onChange: (next: string) => void; error?: string | null }) {
  const [visible, setVisible] = useState(false);
  const score = [value.length >= 8, /[A-Z]/.test(value), /[a-z]/.test(value), /\d/.test(value)].filter(Boolean).length;
  return (
    <div className="field-with-action">
      <FloatingField label={label} type={visible ? 'text' : 'password'} dir="ltr" value={value} onChange={onChange} error={error} autoComplete="new-password" />
      <button type="button" className="field-action" aria-pressed={visible} aria-label={visible ? 'پنهان کردن رمز' : 'نمایش رمز'} onClick={() => setVisible((v) => !v)}>
        {visible ? '🙈' : '👁️'}
      </button>
      <div className="strength" data-score={score} aria-hidden="true">
        {[1, 2, 3, 4].map((step) => <span key={step} className={score >= step ? 'on' : undefined} />)}
      </div>
    </div>
  );
}
```

```css
.field {
  position: relative;
  padding-top: 8px;
}

.field input {
  width: 100%;
  min-height: 48px;
  padding: 20px 16px 8px;
  border: 1px solid var(--border);
  border-radius: 12px;
  background: var(--surface);
  color: var(--text);
  font: inherit;
}

.field label {
  position: absolute;
  inset-inline-start: 16px;
  top: 24px;
  color: var(--muted);
  font-size: 15px;
  pointer-events: none;
  transition: transform 150ms ease, font-size 150ms ease, color 150ms ease;
}

.field input:focus + label,
.field input:not(:placeholder-shown) + label {
  transform: translateY(-14px);
  font-size: 12px;
  color: var(--primary);
}

.field input:focus-visible {
  outline: 2px solid var(--primary);
  outline-offset: 2px;
}

.field.has-error input {
  border-color: var(--danger);
}

.field-error {
  margin: 4px 0 0;
  color: var(--danger);
  font-size: 13px;
}

.field-hint {
  margin: 4px 0 0;
  color: var(--muted);
  font-size: 13px;
}

.field-with-action {
  position: relative;
}

.field-action {
  position: absolute;
  inset-inline-end: 4px;
  top: 12px;
  width: 48px;
  height: 48px;
  border: 0;
  border-radius: 12px;
  background: transparent;
  cursor: pointer;
}

.strength {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 4px;
  margin-top: 8px;
}

.strength span {
  height: 4px;
  border-radius: 2px;
  background: var(--border);
}

.strength span.on {
  background: var(--primary);
}
```

```tsx
// Quantity stepper - 48px targets, disabled at the bounds.
export function Stepper({ value, min = 1, max = 99, step = 1, onChange, busy, label }: {
  value: number; min?: number; max?: number; step?: number;
  onChange: (next: number) => void; busy?: boolean; label: string;
}) {
  const clamp = (next: number) => Math.min(max, Math.max(min, next));
  return (
    <div className="stepper" role="group" aria-label={label}>
      <button type="button" aria-label="کاهش" disabled={busy || value <= min} onClick={() => onChange(clamp(value - step))}>−</button>
      <output aria-live="polite">{value}</output>
      <button type="button" aria-label="افزایش" disabled={busy || value >= max} onClick={() => onChange(clamp(value + step))}>+</button>
    </div>
  );
}
```

## Checklist

- [ ] Every field has a persistent label, not a placeholder.
- [ ] Controls and in-field icons are at least 48px.
- [ ] Errors are inline, immediate, and wired with `aria-invalid` + `aria-describedby`.
- [ ] `inputmode`, `autocomplete` and `dir="ltr"` set where needed.
- [ ] Paste is allowed on password, code and date fields.
- [ ] One question per row on phones.
- [ ] Hints are shown before the user fails.
- [ ] Stepper and toggle buttons are 48px and disabled at their bounds.
