# OnlineShop design system

One token set and one component vocabulary, shared by `Presentations/backoffice.react`
and `Presentations/WebApp.React`. Both apps import the same two files, so a control in
the admin and a control in the storefront are the same object with the same states.

```text
Presentations/design-system/
  tokens.css       --ds-* variables: OKLCH ramps, semantic roles, neumorphic shadows, glass, radius, spacing, type, elevation, motion, z-index
  components.css   .ds-* classes: button, field, input, check, switch, badge, card, stat, table, tabs, skeleton, empty, tooltip, modal, drawer, pagination
  README.md        this file
```

## Token layers

`tokens.css` is organised in three tiers. A component only ever reads tier 2 or tier 3.

| Tier | Names | Who reads it |
| --- | --- | --- |
| 1. Primitives | `--ds-neutral-0 … --ds-neutral-950`, `--ds-accent-50 … --ds-accent-900` | only the semantic layer |
| 2. Semantic roles | `--ds-color-*`, `--ds-neu-*`, `--ds-glass-*` | components |
| 3. Scales | type, space, radius, elevation, motion, z-index, tap | components |

**Colour space.** Both ramps are OKLCH. Lightness is perceptual, so two steps with the same
L look equally light, and a hue stays stable while chroma changes. The ramps were derived
from the previous sRGB palette and round-trip to the same colours, so the migration changed
no pixels.

**Why 14 neutral steps, not 10.** The palette needs three near-white tones (surface 0.982,
page 0.957, sunken 0.931) and four near-black ones (raised 0.263, text 0.246, surface 0.229,
sunken 0.176). A 10-step ramp collapses those into each other and the dark theme loses its
layering, so `150` and `650` carry the two tones that fall between core steps.

**One accent hue.** The accent ramp is a single teal hue (186). Chroma peaks at the light
end because a dark teal cannot hold much chroma inside sRGB; that is why the dark theme uses
a lighter step rather than a stronger one. Status colours are deliberately *not* derived
from the accent: a warning has to stay amber whatever the brand does.

**Theming.** Light and dark differ only in tier 2, and only by pointing at another ramp
step. `:root[data-theme='dark']` and the `prefers-color-scheme` block carry the same list;
`tokens.test.ts` fails if the two drift apart.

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
11. **No raw colour in a component.** A hex or `rgb()` value means the colour escaped the
    token layer: it will not follow the theme, and the next palette change misses it. Add a
    ramp step or a semantic role instead. `src/styles/tokens.test.ts` enforces this, checks
    that every referenced token exists, that both ramps are ordered light→dark, and that the
    light and dark themes define the same roles.

## GlassCard primitive

The storefront exposes `GlassCard` from `Presentations/WebApp.React/src/components/glass/GlassCard.tsx`.
Its styles live in the already-imported `src/styles/glass.css`:

```tsx
<GlassCard variant="raised" padding="md" radius="lg" as="article">
  {children}
</GlassCard>
```

`variant` is `default`, `raised`, or `interactive`; `padding` is `sm`, `md`, or `lg`; and
`radius` is `md`, `lg`, or `xl`. The page's soft radial background is defined in
`WebApp.React/src/styles/base.css`. Keep glass layers to two levels, retain the visible
border and tint, and use a semantic `as` element when the surface is actionable.

## Neumorphism primitives

The storefront imports `WebApp.React/src/styles/neumorphism.css` after the shared component
styles. It provides `.neu`/`.neu--inset` surfaces, `.neu-btn`, `.neu-input`, and the controlled
`NeuToggle` component. Every shadow references `--neo-light`, `--neo-dark`, `--neo-out`, or
`--neo-in` from `base.css`, so the dark theme recalculates the two shadow directions without
hard-coded shadow colours. The selected switch track uses a flat accent fill; it does not put
a neumorphic shadow on a coloured surface. Form controls, secondary buttons and icon buttons
use the neutral recessed or raised treatment; primary calls to action and panels remain glass.

The toggle is a 48×48 button hit target with `role="switch"`, `aria-checked`, a required
accessible label and controlled `onCheckedChange`. It supports keyboard activation through
native button behavior, visible focus, disabled state, RTL thumb travel, reduced motion and
forced-colors mode.

## Storefront shell

The React shell in `WebApp.React/src/components/layout/` already supplies a sticky, inset glass
header, a right-side glass drawer for the RTL storefront, the floating mobile glass navigation,
and a compact footer card. The shell now composes the shared `.glass` primitive on its header
and footer card; icon actions use the neutral neumorphic primitive. The site-level radial
gradients in `styles/base.css` remain behind the glass layers.

## Product cards

`WebApp.React/src/components/product/ProductCard.tsx` is the shared card for browse, category,
offers, wishlist, recently viewed and featured product grids. It uses the shared glass surface,
4:3 lazy-loaded media, real availability/discount badges, a two-line product name, a prominent
minimum-order price and one full-width glass add-to-cart action. The API does not currently
return rating aggregates, so the card intentionally omits star ratings instead of fabricating
review data. The grid uses a 260px preferred minimum while allowing one card to fit narrow screens.

## Product detail, cart and checkout

`ProductDetailsPage` pairs a 40/60 gallery and glass information panel. Gallery thumbnails
support keyboard navigation; the description/specifications/reviews panels use the tab ARIA
pattern and arrow-key navigation. The quantity selector updates the displayed total and caps
the order at available stock. Weight display stays automatic (grams below 1 kg, kilograms from
1 kg) per the storefront rule. There are no color/size variants or rating aggregates in the
current public product contract, so the UI does not fabricate them.

Cart rows and the order summary use glass surfaces, with a sticky desktop summary. Quantity,
coupon and checkout fields use recessed controls; delivery/payment choices and remove actions
use raised neutral controls. Checkout keeps its two-column desktop layout and switches to one
column on smaller screens, with a glass primary action.

## Contrast reference

| Pair | Ratio | Result |
| --- | --- | --- |
| `--ds-color-text` on `--ds-color-surface` (light body) | 15.30:1 | AA / AAA |
| `--ds-color-text` on `--ds-color-bg` (light body) | 14.23:1 | AA / AAA |
| `--ds-color-text-muted` on `--ds-color-surface` (light muted) | 5.76:1 | AA |
| `--ds-color-accent-contrast` on `--ds-color-accent` (primary button) | 5.47:1 | AA |
| `--ds-color-text` on `--ds-color-surface` (dark body) | 14.88:1 | AA / AAA |
| `--ds-color-text-muted` on `--ds-color-surface` (dark muted) | 7.62:1 | AA |
| `--ds-color-accent-contrast` on `--ds-color-accent` (dark primary button) | 8.84:1 | AA / AAA |

Ratios come from the sRGB relative-luminance formula applied to the resolved token values
(OKLCH → sRGB), so re-check them after any ramp change. Muted text is only for secondary
labels; body copy uses `--ds-color-text`.

## Adding a component

1. Add the `.ds-*` class to `components.css`, built only on `--ds-*` tokens.
2. Define default, `:hover`, `:active`, `:disabled`, `:focus-visible` and a loading state.
3. Add it to the admin style guide page (`/style-guide`) so it is visible in both themes.
