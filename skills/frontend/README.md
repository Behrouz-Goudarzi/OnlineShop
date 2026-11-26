# Frontend skill library

Reusable UI/UX rules for the storefront and back office. Each file is one skill
and contains: **purpose**, **rules**, **do / don't examples**, a **copy-ready
snippet** (React + plain CSS) and a **checklist**.

Name the skill you applied in a code comment so the next reader can trace the
decision:

```tsx
// skill: button-system
```

## How to use

1. Find the screen in the trigger table below.
2. Open the skill file and read **Rules** and **Do / Don't**.
3. Apply the snippet, but keep the project's design tokens (`src/styles/base.css`).
4. Run the skill's **Checklist** before you finish.
5. If a rule cannot be applied, write down which rule and why.

## Skills

| # | Skill | File | Trigger — use when |
| --- | --- | --- | --- |
| 1 | Bottom navigation | [`bottom-navigation.md`](./bottom-navigation.md) | A phone screen needs 4–5 persistent destinations, a search entry, or an overflow sheet |
| 2 | Side navigation | [`side-navigation.md`](./side-navigation.md) | A desktop or tablet screen has a long destination list and a permanent sidebar would eat the content |
| 3 | Card and layout system | [`card-layout-system.md`](./card-layout-system.md) | Any product, promotion, summary or stat tile — spacing, hierarchy, radius, depth, action, motion |
| 4 | Button system | [`button-system.md`](./button-system.md) | Any clickable action, especially choosing the one primary action of a screen |
| 5 | App redesign fixes | [`app-redesign-fixes.md`](./app-redesign-fixes.md) | An old screen looks dated and needs decluttering, a calmer palette and AA contrast |
| 6 | Scroll animations | [`scroll-animations.md`](./scroll-animations.md) | A landing page, gallery, story section or stats block needs scroll-linked motion |
| 7 | Input fields | [`input-fields.md`](./input-fields.md) | Any form: labels, password, search, validation, one-time code, quantity, tags, dates |
| 8 | Onboarding | [`onboarding.md`](./onboarding.md) | A first-time user needs to be taught a flow, a permission or a setup |
| 9 | Popovers | [`popovers.md`](./popovers.md) | A small overlay: tooltip, dropdown, context menu, info card, date picker, reactions, hover card, share |
| 10 | Progress indicators | [`progress-indicators.md`](./progress-indicators.md) | A multi-step flow, an order status, a setup checklist or an upload needs to show position |
| 11 | Page transitions | [`page-transitions.md`](./page-transitions.md) | Navigating between screens and the change of context needs to be explained |
| 12 | Glass and neumorphism | [`glass-neumorphism.md`](./glass-neumorphism.md) | The product needs translucent chrome, floating bars, or soft raised controls while text stays readable |

## Patterns inside each skill

| Pattern | Skill file | Trigger |
| --- | --- | --- |
| Search tab that morphs into a field | `bottom-navigation.md` | The bar has a search icon and the search screen is a destination |
| More sheet for extra destinations | `bottom-navigation.md` | There are more than five destinations |
| Hide-on-scroll bar | `bottom-navigation.md` | A long list or feed sits under the bar |
| Expanding rail | `side-navigation.md` | Desktop destinations do not fit in the top bar |
| 3D recent-screen stack | `side-navigation.md` | The user returns to a few screens repeatedly |
| 8-point spacing | `card-layout-system.md` | Laying out any card or panel |
| Three type sizes, one loud element | `card-layout-system.md` | A card has a title, meta and price |
| Nested radius | `card-layout-system.md` | A rounded element sits inside a rounded card |
| Border plus soft shadow | `card-layout-system.md` | A card needs to feel raised |
| Full-width 48px action | `card-layout-system.md` | A card has one main action |
| 4px / 200ms hover lift | `card-layout-system.md` | A card is hoverable |
| Primary / secondary / ghost / destructive | `button-system.md` | Choosing a button style |
| Button state set | `button-system.md` | Any button, always |
| Declutter and calm palette | `app-redesign-fixes.md` | Modernising a legacy screen |
| Segmented control | `app-redesign-fixes.md` | Two or three mutually exclusive options |
| Zoom-out hero | `scroll-animations.md` | Landing page hero |
| Blur-in | `scroll-animations.md` | One block needs attention |
| Scroll snap | `scroll-animations.md` | Onboarding or story sections |
| Stacking cards | `scroll-animations.md` | Feature list with 3–5 items |
| Shrinking header | `scroll-animations.md` | A long title must survive on a phone |
| Tilt-in | `scroll-animations.md` | Gallery items |
| Count-up numbers | `scroll-animations.md` | A real, sourced statistic |
| Mask reveal | `scroll-animations.md` | Portfolio or category imagery |
| Floating label | `input-fields.md` | Any text field |
| Password with show/hide and strength | `input-fields.md` | Sign-up or change password |
| Search with live suggestions | `input-fields.md` | Product search |
| Inline validation | `input-fields.md` | Required or formatted fields |
| One-time code | `input-fields.md` | OTP login or verification |
| Quantity stepper | `input-fields.md` | Cart line or product quantity |
| Tags input | `input-fields.md` | Keywords, skills, interests |
| Date mask | `input-fields.md` | Bookings and birth dates |
| Value carousel | `onboarding.md` | First launch |
| Coach mark | `onboarding.md` | One key action needs pointing at |
| Checklist | `onboarding.md` | Setup progress across sessions |
| Product tour | `onboarding.md` | Complex dashboard |
| Permission priming | `onboarding.md` | Before any OS permission prompt |
| Interests picker | `onboarding.md` | Personalising a feed |
| Empty state with one button | `onboarding.md` | Zero data on a screen |
| Setup wizard | `onboarding.md` | Account or shop setup |
| Tooltip | `popovers.md` | A short hint on an icon |
| Dropdown | `popovers.md` | Pick one option |
| Context menu | `popovers.md` | Row actions on long-press |
| Info card | `popovers.md` | Explain a setting |
| Date picker | `popovers.md` | Booking a slot |
| Reactions bar | `popovers.md` | Quick chat replies |
| Hover card | `popovers.md` | Preview a profile or product |
| Share popover | `popovers.md` | Share a product |
| Stepper | `progress-indicators.md` | Multi-step form |
| Vertical timeline | `progress-indicators.md` | Order tracking |
| Segments | `progress-indicators.md` | Stories or onboarding |
| Pager dots | `progress-indicators.md` | Swipeable intro |
| Progress ring | `progress-indicators.md` | Tight space, upload, avatar |
| Checkout tabs | `progress-indicators.md` | Cart → shipping → payment |
| Step counter | `progress-indicators.md` | One question at a time |
| Setup checklist | `progress-indicators.md` | Tasks completed over time |
| Slide | `page-transitions.md` | Drilling into content |
| Fade | `page-transitions.md` | Same-level navigation |
| Zoom | `page-transitions.md` | Media viewer |
| Shared element | `page-transitions.md` | Card → detail of the same object |
| Modal sheet | `page-transitions.md` | Quick task |
| Flip | `page-transitions.md` | Two related views |
| Circle reveal | `page-transitions.md` | Theme change |
| Card stack | `page-transitions.md` | Moving through a list |
| Floating glass header | `glass-neumorphism.md` | The header must stay reachable without touching the viewport edges |
| Dense glass overlay | `glass-neumorphism.md` | A menu, dropdown or popover sits over unknown content |
| Neumorphic control | `glass-neumorphism.md` | A button, stepper or input needs a pressed or raised look |

## Shared non-negotiables

These apply to every skill and are not repeated in each checklist:

- **48×48px minimum touch target.**
- **Visible `:focus-visible` ring** on every interactive element.
- **WCAG AA contrast**: 4.5:1 body text, 3:1 large text and UI borders.
- **`prefers-reduced-motion: reduce`** removes or shortens every animation.
- **Semantic HTML first**: `button`, `nav`, `label`, `ol`, `dialog` — ARIA only
  where the element cannot express the role.
- **Persian, right-to-left**: product labels in Persian, `dir="rtl"` on the
  document, `dir="ltr"` only for email, password, codes and dates.
- **No invented statistics or copy claims.**
