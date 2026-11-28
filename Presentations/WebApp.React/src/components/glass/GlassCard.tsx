import { createElement, type ElementType, type HTMLAttributes, type ReactNode } from 'react';

export interface GlassCardProps extends HTMLAttributes<HTMLElement> {
  variant?: 'default' | 'raised' | 'interactive';
  padding?: 'sm' | 'md' | 'lg';
  radius?: 'md' | 'lg' | 'xl';
  as?: ElementType;
  children: ReactNode;
}

/**
 * A reusable translucent surface for content. Keep glass layers to two levels deep.
 * For a clickable card, render a semantic element such as `a` or `button` with `as`.
 */
export function GlassCard({
  variant = 'default',
  padding = 'md',
  radius = 'lg',
  as = 'div',
  className,
  children,
  ...attributes
}: GlassCardProps) {
  const classes = [
    'glass',
    `glass--${variant}`,
    `glass--padding-${padding}`,
    `glass--radius-${radius}`,
    className
  ]
    .filter(Boolean)
    .join(' ');

  return createElement(as, { ...attributes, className: classes }, children);
}
