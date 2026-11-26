# Side navigation

Group: Navigation · Platforms: desktop, tablet, wide screens · Depends on: none

## Purpose

Carry a long destination list on wide screens without a permanent 280px column
that eats the content area. Two shapes are allowed: **reveal on demand** (a rail
that expands) and **3D stack** (recent screens as a shallow deck).

## Rules

1. **Default to a rail, not a drawer.** Collapsed width 72px with icons; expanded
   240–280px with icons plus labels. The rail never pushes content on hover — it
   overlays or expands the grid column explicitly.
2. **Reveal on demand.** Expand on hover *and* on keyboard focus, collapse on
   Escape and on focus leaving the nav. Pin/unpin with an explicit control so the
   user's choice survives reloads.
3. **The 3D stack shows recent screens, not menu items.** At most five cards,
   each offset by 8px and 2°, with the front card interactive and the rest
   reachable by click or arrow keys. Never hide a destination only inside the
   stack.
4. **Sections, not a flat list.** Group with a small uppercase label and a 24px
   gap between groups; 8px between items.
5. **48px rows**, 12px horizontal inset, 8px radius, active row gets a filled
   background and a 3px inline-start bar.
6. **Collapsed rail keeps tooltips.** Every icon-only row shows its label in a
   tooltip on hover and focus.
7. **Below 900px the rail disappears** and bottom navigation takes over.
8. **Transform-only animation**, 200ms, `prefers-reduced-motion` respected.

## Do / Don't

| Do | Don't |
| --- | --- |
| 72px icon rail that expands to 240px on demand | Permanent 280px sidebar on a 1280px laptop |
| Tooltip on every collapsed icon | Icon-only rail with no labels anywhere |
| Recent screens stacked with 8px offset | Menu items scattered in 3D with no order |
| Pin control that persists | Rail that re-expands on every page load |
| Sections with labels | 22 flat links in one column |

## Copy-ready snippet

```tsx
// skill: side-navigation
import { useState } from 'react';
import { NavLink } from 'react-router-dom';

export function SideNav({ groups }: { groups: { label: string; items: { to: string; label: string; icon: string }[] }[] }) {
  const [pinned, setPinned] = useState(false);
  const [hovered, setHovered] = useState(false);
  const expanded = pinned || hovered;

  return (
    <nav
      className={`side-nav${expanded ? ' is-expanded' : ''}`}
      aria-label="ناوبری اصلی"
      onMouseEnter={() => setHovered(true)}
      onMouseLeave={() => setHovered(false)}
      onFocus={() => setHovered(true)}
      onBlur={(event) => {
        if (!event.currentTarget.contains(event.relatedTarget as Node)) setHovered(false);
      }}
      onKeyDown={(event) => {
        if (event.key === 'Escape') setHovered(false);
      }}
    >
      {groups.map((group) => (
        <div className="side-nav-group" key={group.label}>
          <p className="side-nav-label">{group.label}</p>
          {group.items.map((item) => (
            <NavLink key={item.to} to={item.to} title={item.label} className="side-nav-item">
              <span aria-hidden="true">{item.icon}</span>
              <span className="side-nav-text">{item.label}</span>
            </NavLink>
          ))}
        </div>
      ))}
      <button type="button" className="side-nav-pin" aria-pressed={pinned} onClick={() => setPinned((value) => !value)}>
        {pinned ? 'باز نگه‌داشتن' : 'سنجاق کردن'}
      </button>
    </nav>
  );
}
```

```css
.side-nav {
  position: sticky;
  top: 80px;
  width: 72px;
  padding: 16px 8px;
  border: 1px solid var(--border);
  border-radius: 20px;
  background: var(--surface);
  transition: width 200ms ease;
  overflow: hidden;
}

.side-nav.is-expanded {
  width: 248px;
}

.side-nav-item {
  display: flex;
  align-items: center;
  gap: 12px;
  min-height: 48px;
  padding-inline: 12px;
  border-radius: 8px;
  color: var(--muted);
}

.side-nav-item.active {
  background: color-mix(in srgb, var(--primary) 12%, var(--surface));
  color: var(--text);
  box-shadow: inset 3px 0 0 var(--primary);
}

.side-nav-text {
  white-space: nowrap;
  opacity: 0;
  transition: opacity 150ms ease;
}

.side-nav.is-expanded .side-nav-text {
  opacity: 1;
}

@media (max-width: 900px) {
  .side-nav {
    display: none;
  }
}
```

## Checklist

- [ ] Rail is 72px collapsed, 240–280px expanded.
- [ ] Expansion works on hover and on keyboard focus; Escape collapses.
- [ ] Pin state persists across reloads.
- [ ] Collapsed icons still expose their label (tooltip or `title`).
- [ ] Rows are 48px with a visible active indicator.
- [ ] Groups are separated by 24px, items by 8px.
- [ ] Hidden below 900px in favour of bottom navigation.
- [ ] Reduced motion removes the width transition.
