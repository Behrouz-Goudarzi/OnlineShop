# Glass and neumorphism

Group: Visual system · Platforms: all · Depends on: card-layout-system, app-redesign-fixes

## Purpose

A translucent, softly raised surface system: glass for chrome and content,
neumorphism for controls. The hard part is not the blur — it is keeping text
readable and controls identifiable once everything is semi-transparent.

## Rules

1. **Two glass densities, never one.** Chrome and content use light glass
   (55–60% opacity). Menus, dropdowns, popovers and sheets use dense glass
   (88–92%) because they sit over unknown content.
2. **The overlay is the exception to transparency.** If a menu row is hard to
   read, raise its background opacity before touching the text colour.
3. **Every glass surface needs a 1px border.** A hairline in white (light theme)
   or white at 12–14% (dark theme) draws the edge that blur alone loses.
4. **Floating chrome, not edge-to-edge.** Header and bottom bar are inset 12–16px
   from the sides and 12–14px from the top or bottom, with a 20–24px radius.
5. **Neumorphism is for controls, not for text containers.** Buttons, steppers,
   toggles and inputs get the dual shadow; cards get glass plus a soft lift.
6. **Two shadows, one light source.** Light from the top-left, dark from the
   bottom-right, both low alpha. Pressed states invert to an inset shadow.
7. **Never lighten a filled button to fake depth.** A white-mixed gradient drops
   white-on-green below 4.5:1; use the darker brand stops and a 1px inset
   highlight instead.
8. **Control edges keep 3:1.** Glass borders are decorative; inputs, secondary
   buttons and icon buttons use the solid `--border-control` token.
9. **Give the blur something to blur.** A flat page background makes glass look
   like grey paint; add two or three low-alpha colour fields behind it.
10. **Fall back to solid.** `@supports not (backdrop-filter: blur(1px))` swaps in
    the opaque surface so contrast never depends on a blur that is missing.
11. **Hover is for precise pointers only.** Wrap every `:hover` rule in
    `@media (hover: hover) and (pointer: fine)`. On a touch screen a hover style
    sticks after the tap and the element looks stuck.
12. **Press is the feedback, not hover.** `:active` fires on pointer down and
    clears on release, which is exactly "nothing changes until I let go". Set
    `transition: none` inside `:active` so the sink is instant, and declare press
    rules after the hover block so they win the cascade.
13. **Keep the press small.** 1px down plus an inset shadow reads as a physical
    key. Scaling, bouncing or colour flashing reads as a bug.

## Do / Don't

| Do | Don't |
| --- | --- |
| Header inset 14px top, 16px sides, radius 22px | Header glued to all three edges |
| Sheet at 92% opacity with 28px blur | Sheet at 55% opacity over product photos |
| Menu rows with their own translucent panel + border | Menu rows separated only by blur |
| `linear-gradient(145deg, var(--primary), var(--primary-strong))` | Mixing white into the brand colour for a "glow" |
| Inset shadow for a pressed button | Scale-down animation for a press |
| Solid `--border-control` on inputs | White 50% border on a white glass field |
| Opaque fallback when blur is unsupported | Relying on `backdrop-filter` alone |
| `@media (hover: hover) and (pointer: fine)` around hover | `:hover` on a touch screen |
| `:active` sinks 1px with an inset shadow | Hover as the only press feedback |
| Primary action on its own row inside a narrow card | Full-width button squeezed next to two 48px icons |

## Copy-ready snippet

```css
/* skill: glass-neumorphism */
:root {
  --glass-bg: rgba(255, 255, 255, 0.55);
  --glass-bg-strong: rgba(255, 255, 255, 0.92);
  --glass-border: rgba(255, 255, 255, 0.75);
  --glass-border-soft: rgba(255, 255, 255, 0.5);
  --glass-blur: 18px;
  --glass-shadow: 0 14px 36px rgba(58, 45, 28, 0.14);
  --neo-light: rgba(255, 255, 255, 0.95);
  --neo-dark: rgba(116, 96, 66, 0.22);
  --neo-out: 4px 4px 10px var(--neo-dark), -4px -4px 10px var(--neo-light);
  --neo-out-sm: 2px 2px 6px var(--neo-dark), -2px -2px 6px var(--neo-light);
  --neo-in: inset 4px 4px 9px var(--neo-dark), inset -4px -4px 9px var(--neo-light);
  --glass-sheen: inset 0 1px 0 rgba(255, 255, 255, 0.7), inset 0 -1px 0 rgba(255, 255, 255, 0.22);
}

[data-theme='dark'] {
  --glass-bg: rgba(33, 29, 23, 0.55);
  --glass-bg-strong: rgba(33, 29, 23, 0.92);
  --glass-border: rgba(255, 255, 255, 0.14);
  --glass-border-soft: rgba(255, 255, 255, 0.08);
  --neo-light: rgba(255, 255, 255, 0.06);
  --neo-dark: rgba(0, 0, 0, 0.55);
}

body {
  background:
    radial-gradient(1100px 560px at 10% -12%, color-mix(in srgb, var(--primary) 16%, transparent), transparent 62%),
    radial-gradient(900px 520px at 94% -4%, color-mix(in srgb, var(--accent) 14%, transparent), transparent 64%),
    var(--bg);
  background-attachment: fixed;
}

/* Floating chrome */
.site-header {
  position: sticky;
  top: 14px;
  margin: 14px 16px 0;
  border: 1px solid var(--glass-border);
  border-radius: 22px;
  background: var(--glass-bg);
  backdrop-filter: blur(var(--glass-blur)) saturate(160%);
  box-shadow: var(--glass-shadow), var(--neo-out);
}

/* Content surface */
.card {
  border: 1px solid var(--glass-border);
  border-radius: 20px;
  background: var(--glass-bg);
  backdrop-filter: blur(var(--glass-blur)) saturate(150%);
  box-shadow: var(--glass-shadow), var(--neo-out);
}

/* Overlay: denser glass, separated rows */
.sheet,
.menu,
.popover {
  border: 1px solid var(--glass-border);
  background: var(--glass-bg-strong);
  backdrop-filter: blur(28px) saturate(180%);
  box-shadow: 0 18px 48px rgba(0, 0, 0, 0.28);
}

.sheet-item,
.menu button {
  border: 1px solid var(--glass-border-soft);
  background: color-mix(in srgb, var(--surface) 62%, transparent);
  box-shadow: var(--neo-out-sm);
  font-weight: 600;
}

/* Controls */
.button-primary {
  background: linear-gradient(145deg, var(--primary), var(--primary-strong));
  box-shadow: var(--neo-out-sm), inset 0 1px 0 rgba(255, 255, 255, 0.35);
}

.button-primary:active:not(:disabled) {
  box-shadow: var(--neo-in);
}

input,
select,
textarea {
  background: color-mix(in srgb, var(--surface) 62%, transparent);
  box-shadow: var(--neo-in);
  border: 1px solid var(--border-control);
}

@supports not ((backdrop-filter: blur(1px)) or (-webkit-backdrop-filter: blur(1px))) {
  .site-header,
  .sheet,
  .menu,
  .popover,
  .card {
    background: var(--surface);
  }
}
```

```css
/* Press-only interaction */
a, button, .button, .icon-button, .sheet-item, .product-card {
  -webkit-tap-highlight-color: transparent;
  touch-action: manipulation;
}

@media (hover: hover) and (pointer: fine) {
  .button-primary:hover:not(:disabled) { filter: brightness(1.05); }
  .product-card:hover { transform: translateY(-4px); }
}

.button:active:not(:disabled),
.product-card:active {
  transform: translateY(1px);
  box-shadow: var(--neo-in);
  transition: none;
}
```

## Checklist

- [ ] Chrome is inset from the top and both sides, with a 20–24px radius.
- [ ] Light glass for chrome and content; dense glass (≥88%) for overlays.
- [ ] Every glass surface has a 1px hairline border.
- [ ] Overlay rows have their own background, border and weight.
- [ ] Filled buttons keep ≥4.5:1 for the label; no white-mixed gradient.
- [ ] Inputs and secondary controls use the 3:1 `--border-control` token.
- [ ] Pressed states switch to the inset shadow.
- [ ] Page has low-alpha colour fields so the blur is visible.
- [ ] Opaque fallback exists for browsers without `backdrop-filter`.
- [ ] Every `:hover` rule sits inside a precise-pointer media query.
- [ ] Press sinks 1px with an inset shadow and no transition.
- [ ] Press rules are declared after the hover block.
- [ ] A narrow card puts the primary action on its own row.
