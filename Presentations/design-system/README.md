# OnlineShop design system

One token set and one component vocabulary, shared by `Presentations/backoffice.react`
and `Presentations/WebApp.React`. Both apps import the same two files, so a control in
the admin and a control in the storefront are the same object with the same states.

```text
Presentations/design-system/
  tokens.css       --ds-* variables: colour, neumorphic shadows, glass, radius, spacing, type, motion, z-index
  components.css   .ds-* classes: button, field, input, check, switch, badge, card, stat, table, tabs, skeleton, empty, tooltip, modal, drawer, pagination
  README.md        this file
```

## How each app consumes it

| App | Entry point |
| --- | --- |
| Admin | `src/styles/global.css` imports `../../../design-system/tokens.css` and `components.css` |
| Storefront | `src/main.tsx` imports `../../design-system/tokens.css` and `components.css` |

Both Vite configs allow the parent directory in `server.fs.allow` so the dev server can
serve the shared files. Production builds inline the CSS at build time.

## Usage rules

1. **Neumorphism is for controls.** Buttons, inputs, toggles, data cards and stat tiles use
   `--ds-shadow-raised` / `--ds-shadow-pressed`.
2. **Glass is for layers.** Header, sidebar, modal, drawer, dropdown, toast and hero
   overlays use `.ds-glass` or the glass tokens. Do not stack more than two blur layers on
   one screen; mobile drops the blur radius to 10px automatically.
3. **Readability first.** Body text uses `--ds-color-text` on `--ds-color-surface`, which is
   at or above WCAG AA (4.5:1) in both themes. `--ds-color-text-muted` is only for
   secondary labels, never for body copy.
4. **Shadow never carries state.** Every control also has a 1px border and a
   `:focus-visible` ring, so state survives forced-colors mode and low-contrast displays.
5. **Press belongs to the pointer.** `:active` keeps the pressed shadow while the button is
   held; it only lifts back on release.
6. **48px touch targets.** `--ds-tap` is the minimum for every interactive element,
   including icon-only buttons.
7. **Nested corners.** An inner element's radius is the outer radius minus the padding
   between them (`--ds-radius-lg` card with `--ds-space-5` padding → `--ds-radius-sm` inner).
8. **8-point spacing.** Use `--ds-space-*`; do not invent intermediate values.
9. **Motion is optional.** All durations collapse to 1ms under `prefers-reduced-motion`.
10. **Theme.** Set `data-theme="light"` or `data-theme="dark"` on `<html>`. With no
    attribute the system preference wins.

## Contrast reference

| Pair | Ratio | Result |
| --- | --- | --- |
| `#16241f` on `#f7faf8` (light body) | 14.9:1 | AA / AAA |
| `#566661` on `#f7faf8` (light muted) | 5.3:1 | AA |
| `#ffffff` on `#0f766e` (primary button) | 5.1:1 | AA |
| `#e6f1ec` on `#12201c` (dark body) | 13.4:1 | AA / AAA |
| `#9fb3ac` on `#12201c` (dark muted) | 6.4:1 | AA |
| `#06231f` on `#4fd1c0` (dark primary button) | 9.6:1 | AA / AAA |

Ratios were computed from the sRGB relative-luminance formula; re-check after any palette
change.

## Adding a component

1. Add the `.ds-*` class to `components.css`, built only on `--ds-*` tokens.
2. Define default, `:hover`, `:active`, `:disabled`, `:focus-visible` and a loading state.
3. Add it to the admin style guide page (`/style-guide`) so it is visible in both themes.
