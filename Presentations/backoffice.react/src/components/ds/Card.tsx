import type { ReactNode } from 'react';

export function Card({ title, children, actions, variant = 'default' }: { title?: string; children: ReactNode; actions?: ReactNode; variant?: 'default' | 'glass' }) {
  return (
    <section className={`ds-card${variant === 'glass' ? ' ds-card--glass' : ''}`}>
      {(title || actions) && (
        <header style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 'var(--ds-space-3)' }}>
          {title && <h2 className="ds-card__title">{title}</h2>}
          {actions}
        </header>
      )}
      <div className="ds-card__body">{children}</div>
    </section>
  );
}

export interface StatTileProps {
  label: string;
  value: string;
  /** Optional short delta, e.g. "+۱۲٪ نسبت به دیروز". */
  delta?: { text: string; direction: 'up' | 'down' | 'flat' };
}

/** skill: card-and-layout — one loud number, one quiet label. */
export function StatTile({ label, value, delta }: StatTileProps) {
  return (
    <div className="ds-stat">
      <span className="ds-stat__label">{label}</span>
      <span className="ds-stat__value">{value}</span>
      {delta && (
        <span className={delta.direction === 'down' ? 'ds-stat__delta--down' : 'ds-stat__delta--up'}>
          {delta.text}
        </span>
      )}
    </div>
  );
}
