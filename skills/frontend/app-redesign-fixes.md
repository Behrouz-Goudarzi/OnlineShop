# App redesign fixes

Group: Modernisation · Platforms: all · Depends on: card-layout-system, button-system

## Purpose

A repeatable checklist for turning an old, noisy app screen into a calm modern
one without a redesign brief. Use it when a screen "looks dated" and nobody can
say why.

## Rules

1. **Remove clutter, ads and noise.** One banner per screen at most, and only if
   it is the screen's purpose. Kill decorative dividers, double borders, badges
   with no action, and every "hot deal" sticker that is not a real offer.
2. **One calm palette.** One brand hue, one neutral ramp, one accent for
   emphasis, one danger colour. Tint the brand hue at low opacity for surfaces
   instead of adding new hues.
3. **Text contrast meets WCAG AA**: 4.5:1 for body text, 3:1 for text at 24px+
   or 19px bold. Check muted text on the page background, not just on white.
4. **Clear hierarchy**: bold product name, clear price, quiet meta. Three sizes,
   one loud element.
5. **8-point spacing grid** everywhere, including the screen's outer padding.
6. **Segmented controls and steppers for choices** instead of free-text fields
   and dropdowns for two or three options.
7. **One primary button per screen.** Everything else is secondary or ghost.
8. **Icon tab bar instead of a row of small text links** on phones.
9. **Keep the state you already have.** Redesigning must not remove loading,
   empty, error or disabled states — restyle them.

## Do / Don't

| Do | Don't |
| --- | --- |
| `--muted: #6f6455` (5.3:1 on the page) | `#a0a0a0` muted text on `#f7f4ee` (2.4:1) |
| One accent used for the price and the active tab | Six accent colours, one per section |
| Segmented control for "ارسال / تحویل حضوری" | Dropdown with two options |
| Remove a banner that does not sell anything | Keep three banners and add a fourth |
| Icon tab bar on phones | Six 12px text links in a row |
| Restyle the skeleton loader | Delete the loader and flash empty content |

## Copy-ready snippet

```css
/* skill: app-redesign-fixes */
:root {
  /* One hue, one neutral ramp, one accent, one danger. */
  --bg: #f7f4ee;
  --surface: #ffffff;
  --surface-muted: #f1ece2;
  --text: #2a241d;        /* 13.4:1 on --bg */
  --muted: #6f6455;       /* 5.3:1 on --bg - AA for body text */
  --primary: #4d7c3a;     /* 4.9:1 with a white label */
  --primary-strong: #3c632d;
  --primary-contrast: #ffffff;
  --accent-text: #8a5a12; /* 5.4:1 on --bg; raw #c98a2b is 2.7:1 - never for text */
  --danger: #b3402f;      /* 5.7:1 on white */
  --border: #e4dccd;

  /* 8-point grid */
  --space-1: 4px;
  --space-2: 8px;
  --space-3: 16px;
  --space-4: 24px;
  --space-5: 32px;
  --space-6: 48px;
}
```

```tsx
// Segmented control replaces a two-option dropdown.
export function Segmented({ value, options, onChange }: {
  value: string;
  options: { value: string; label: string }[];
  onChange: (next: string) => void;
}) {
  return (
    <div className="segmented" role="radiogroup">
      {options.map((option) => (
        <button
          key={option.value}
          type="button"
          role="radio"
          aria-checked={value === option.value}
          className={value === option.value ? 'is-selected' : undefined}
          onClick={() => onChange(option.value)}
        >
          {option.label}
        </button>
      ))}
    </div>
  );
}
```

```css
.segmented {
  display: flex;
  gap: 4px;
  padding: 4px;
  border-radius: 12px;
  background: var(--surface-muted);
}

.segmented button {
  flex: 1;
  min-height: 48px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--muted);
  font: inherit;
  cursor: pointer;
}

.segmented button.is-selected {
  background: var(--surface);
  color: var(--text);
  font-weight: 600;
  box-shadow: 0 1px 3px rgb(0 0 0 / 10%);
}
```

## Checklist

- [ ] No banner, badge or divider that does not serve the screen's purpose.
- [ ] One brand hue, one accent, one danger colour.
- [ ] Body text ≥ 4.5:1 against its real background; large text ≥ 3:1.
- [ ] Three type sizes; the product name is bold and the price is the loud element.
- [ ] All spacing from the 8-point scale.
- [ ] Two or three options use a segmented control; quantities use a stepper.
- [ ] One primary button on the screen.
- [ ] Phones get an icon tab bar, not a row of small text links.
- [ ] Loading, empty, error and disabled states were restyled, not removed.
