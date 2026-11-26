# Card and layout system

Group: Card and layout · Platforms: all · Depends on: design tokens

## Purpose

One card recipe that makes every product, promotion and summary tile feel like
part of the same product. Six rules — spacing, hierarchy, radius, depth, action,
motion — applied together. Read the whole file; the rules only work as a set.

## Rules

### 1. Spacing — 8-point grid

- Scale: `4 · 8 · 16 · 24 · 32 · 48 · 64`. No 13px, no 22px.
- **Card padding is 24px** on all four sides.
- **Inner gaps are smaller than the outer edge padding**: 8px between a title and
  its meta line, 12–16px between blocks. If an inner gap reaches 24px the card
  reads as two cards.

### 2. Hierarchy — three type sizes, one loud element

- Exactly three sizes per card: **meta** 12–13px, **body/title** 15–16px,
  **loud** 20–24px.
- **One loud element only: the price.** The title is weight 600 at body size. If
  the title and the price are both 24px, neither wins.
- No fourth size, no all-caps shouting, no more than two weights.

### 3. Radius — nested corners

- Outer card radius `R`, padding `P` → inner radius `R − P`, floored at 4px.
- Example: `R = 20px`, `P = 24px` → inner elements get `8px` (visually matched
  after the floor), media corners follow the outer radius.
- Never nest a 20px radius inside a 20px radius; the inner corner looks fatter
  than the outer one.

### 4. Depth — border plus shadow

- **1px border** for the edge (works on any background, including images).
- **Soft shadow** for lift: `0 8px 24px rgb(0 0 0 / 8%)`, never a hard drop
  shadow and never a shadow without a border.
- Shadow appears on hover; the resting card keeps the border only.

### 5. Action — one full-width 48px button

- One primary action per card, **full width, 48px tall**, with a **save icon**
  when the action stores something.
- Secondary actions (wishlist, compare) are icon buttons at 48×48px beside it,
  never a second full-width button.

### 6. Motion — 4px lift, 200ms

- Hover: `translateY(-4px)` plus the shadow, `200ms ease`.
- Pressed: `translateY(0)` and a 1px inset shadow so the card feels pushed back.
- Nothing else moves. No scale, no rotation, no colour flash on the whole card.

## Do / Don't

| Do | Don't |
| --- | --- |
| `padding: 24px`, inner `gap: 8px` | `padding: 14px`, inner `gap: 24px` |
| Price at 22px/700, title at 15px/600 | Title and price both 22px/700 |
| `border: 1px solid var(--border)` + soft shadow on hover | Shadow only, or a 3px coloured border |
| One full-width 48px "افزودن به سبد" button | Two stacked full-width buttons |
| `translateY(-4px)` in 200ms | `scale(1.05)` in 500ms |
| Inner radius `max(4px, 20px - 24px)` | Inner radius equal to the outer radius |

## Copy-ready snippet

```tsx
// skill: card-layout-system
export function ProductCard({ product, onAdd, busy }: { product: Product; onAdd: () => void; busy: boolean }) {
  return (
    <article className="card">
      <a className="card-media" href={`/products/${product.id}`}>
        <img src={product.imageUrl} alt={product.name} loading="lazy" decoding="async" width={320} height={240} />
      </a>
      <div className="card-body">
        <a className="card-title" href={`/products/${product.id}`}>{product.name}</a>
        <small className="card-meta">{product.unit}</small>
        <p className="card-price">{product.priceLabel}</p>
        <div className="card-actions">
          <button type="button" className="btn btn-primary btn-block" onClick={onAdd} disabled={busy}>
            <span aria-hidden="true">🛒</span>
            افزودن به سبد
          </button>
          <button type="button" className="btn btn-icon" aria-label="ذخیره محصول" aria-pressed={false}>🤍</button>
        </div>
      </div>
    </article>
  );
}
```

```css
:root {
  --space-1: 4px;
  --space-2: 8px;
  --space-3: 16px;
  --space-4: 24px;
  --space-5: 32px;
  --card-radius: 20px;
  --card-padding: 24px;
  --radius-inner: max(4px, calc(var(--card-radius) - var(--card-padding)));
}

.card {
  display: flex;
  flex-direction: column;
  border: 1px solid var(--border);
  border-radius: var(--card-radius);
  background: var(--surface);
  overflow: hidden;
  transition: transform 200ms ease, box-shadow 200ms ease;
}

.card:hover {
  transform: translateY(-4px);
  box-shadow: 0 8px 24px rgb(0 0 0 / 8%);
}

.card:active {
  transform: translateY(0);
  box-shadow: inset 0 1px 2px rgb(0 0 0 / 12%);
}

.card-body {
  display: grid;
  gap: var(--space-2);
  padding: var(--card-padding);
}

.card-title {
  font-size: 15px;
  font-weight: 600;
  line-height: 1.6;
}

.card-meta {
  font-size: 12px;
  color: var(--muted);
}

.card-price {
  margin: 0;
  font-size: 22px;
  font-weight: 700;
  line-height: 1.4;
}

.card-actions {
  display: flex;
  gap: var(--space-2);
  margin-top: var(--space-2);
}

.btn-block {
  flex: 1;
  min-height: 48px;
}

@media (prefers-reduced-motion: reduce) {
  .card {
    transition: none;
  }
  .card:hover,
  .card:active {
    transform: none;
  }
}
```

## Checklist

- [ ] Every spacing value comes from the 8-point scale.
- [ ] Card padding is 24px on all sides.
- [ ] Inner gaps are 8–16px, smaller than the padding.
- [ ] Exactly three type sizes; the price is the only loud element.
- [ ] Inner radius is derived from outer radius minus padding, floored at 4px.
- [ ] Card has a 1px border and a soft shadow only on hover.
- [ ] One full-width 48px primary action; secondary actions are 48×48 icon buttons.
- [ ] Hover lift is 4px in 200ms; pressed returns to 0.
- [ ] Reduced motion removes the lift.
