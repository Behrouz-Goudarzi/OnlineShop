# Progress indicators

Group: Status · Platforms: all · Depends on: none

## Purpose

Tell the user where they are, how much is left, and what comes next. Eight
shapes, one rule: the indicator must be readable without colour.

## Rules

1. **Pick by question, not by looks.** "Where am I in this form?" → stepper.
   "Is my order moving?" → timeline. "How much is left?" → bar or ring.
2. **Always name the steps.** A bare bar with no labels answers nothing.
3. **Current step is text, not only colour.** `aria-current="step"` plus a
   visible label.
4. **Announce changes politely**: `aria-live="polite"` on the step counter, never
   on every progress tick.
5. **Indeterminate work gets an indeterminate indicator.** A fake 90% bar is a
   lie.
6. **Numbers are formatted in the product locale** (`Intl.NumberFormat('fa-IR')`).
7. **48px targets** for every dot, tab or step the user can tap.
8. **Reduced motion**: no spinning ring, no animated fill; show the value.

## The eight patterns

| Pattern | Use for | Key detail |
| --- | --- | --- |
| Stepper | Multi-step forms | Numbered circles + labels, completed steps are links back |
| Vertical timeline | Order tracking | Time or status per node, current node emphasised |
| Segments | Stories, onboarding | Thin bars at the top, 3–5 segments, tap to jump |
| Pager dots | Swipeable intro | 48px tap area, active dot is wider |
| Progress ring | Tight space (avatar, upload) | `stroke-dasharray`, value in the centre |
| Checkout tabs | Cart → shipping → payment | Three labelled tabs, completed ones tappable |
| Step counter | One question at a time | "۲ از ۵" in text, plus a thin bar |
| Checklist | Setup tasks | Persisted per item, count in the heading |

## Do / Don't

| Do | Don't |
| --- | --- |
| `مرحله ۲ از ۳` with labels | A 33% bar with no words |
| Completed steps clickable | Locked steps that look clickable |
| Indeterminate spinner for unknown work | Fake percentage that jumps to 100% |
| Active dot 24px wide, inactive 8px | Five identical 6px dots with 6px targets |
| Timeline with dates or statuses | Timeline of unlabelled dots |
| Ring with the percentage in the middle | Ring with no value |

## Copy-ready snippet

```tsx
// skill: progress-indicators
export function StepProgress({ steps, current }: { steps: string[]; current: number }) {
  return (
    <ol className="step-progress" aria-label="مراحل سفارش">
      {steps.map((step, index) => {
        const state = index < current ? 'done' : index === current ? 'current' : 'todo';
        return (
          <li key={step} className={`step-${state}`} aria-current={state === 'current' ? 'step' : undefined}>
            <span className="step-dot" aria-hidden="true">{state === 'done' ? '✓' : index + 1}</span>
            <span className="step-label">{step}</span>
          </li>
        );
      })}
    </ol>
  );
}

export function ProgressRing({ value, label }: { value: number; label: string }) {
  const clamped = Math.min(100, Math.max(0, value));
  const radius = 26;
  const circumference = 2 * Math.PI * radius;
  return (
    <div className="ring" role="img" aria-label={`${label}: ${clamped}%`}>
      <svg viewBox="0 0 64 64" aria-hidden="true">
        <circle cx="32" cy="32" r={radius} className="ring-track" />
        <circle
          cx="32"
          cy="32"
          r={radius}
          className="ring-value"
          strokeDasharray={circumference}
          strokeDashoffset={circumference * (1 - clamped / 100)}
        />
      </svg>
      <span>{new Intl.NumberFormat('fa-IR').format(clamped)}٪</span>
    </div>
  );
}
```

```css
.step-progress {
  display: flex;
  gap: 8px;
  list-style: none;
  padding: 0;
  margin: 0 0 24px;
}

.step-progress li {
  display: flex;
  align-items: center;
  gap: 8px;
  flex: 1;
  min-height: 48px;
  color: var(--muted);
  font-size: 13px;
}

.step-dot {
  display: grid;
  place-items: center;
  width: 28px;
  height: 28px;
  border-radius: 50%;
  border: 1px solid var(--border);
  font-size: 12px;
  font-weight: 700;
}

.step-done .step-dot {
  background: var(--primary);
  border-color: var(--primary);
  color: var(--primary-contrast);
}

.step-current {
  color: var(--text);
  font-weight: 700;
}

.step-current .step-dot {
  border-color: var(--primary);
  color: var(--primary);
  box-shadow: 0 0 0 3px color-mix(in srgb, var(--primary) 18%, transparent);
}

.ring {
  position: relative;
  display: grid;
  place-items: center;
  width: 64px;
  height: 64px;
}

.ring svg {
  position: absolute;
  inset: 0;
  transform: rotate(-90deg);
}

.ring-track,
.ring-value {
  fill: none;
  stroke-width: 6;
}

.ring-track {
  stroke: var(--surface-muted);
}

.ring-value {
  stroke: var(--primary);
  stroke-linecap: round;
  transition: stroke-dashoffset 300ms ease;
}

.ring span {
  font-size: 13px;
  font-weight: 700;
}

@media (prefers-reduced-motion: reduce) {
  .ring-value {
    transition: none;
  }
}
```

## Checklist

- [ ] The indicator answers a specific question (where / how far / how long).
- [ ] Steps or segments carry labels.
- [ ] Current step uses text plus `aria-current="step"`, not colour alone.
- [ ] Live updates use `aria-live="polite"` and do not fire on every tick.
- [ ] Unknown progress uses an indeterminate indicator.
- [ ] Numbers are formatted with the product locale.
- [ ] Tappable dots, tabs and steps are at least 48px.
- [ ] Reduced motion removes spinning and fill animation.
