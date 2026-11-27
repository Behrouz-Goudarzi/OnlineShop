// skill: loading-states
// Small building blocks for placeholders and busy indicators. Skeletons carry no text, so
// they are hidden from assistive tech; a spinner exposes a status role with a label.
import type { CSSProperties, ReactNode } from 'react';
import styles from './LoadingStates.module.css';

export interface SkeletonProps {
  width?: CSSProperties['width'];
  height?: CSSProperties['height'];
  radius?: CSSProperties['borderRadius'];
  className?: string;
}

/** One shimmering block. */
export function Skeleton({ width = '100%', height = 12, radius, className }: SkeletonProps) {
  return (
    <span
      className={`${styles.skeleton} shimmer ${className ?? ''}`.trim()}
      style={{ width, height, borderRadius: radius }}
      aria-hidden="true"
    />
  );
}

export interface SkeletonTextProps {
  lines?: number;
  className?: string;
}

/** A paragraph placeholder; the last line is shorter so it reads as text. */
export function SkeletonText({ lines = 3, className }: SkeletonTextProps) {
  return (
    <span className={`${styles.text} ${className ?? ''}`.trim()} aria-hidden="true">
      {Array.from({ length: Math.max(1, lines) }, (_, index) => (
        <Skeleton
          key={index}
          className={`${styles.line} ${index === lines - 1 && lines > 1 ? styles.lineShort : ''}`.trim()}
        />
      ))}
    </span>
  );
}

export interface SpinnerProps {
  /** Diameter in px. */
  size?: number;
  /** Announced text. */
  label?: string;
  /** Optional visible text next to the ring. */
  children?: ReactNode;
}

/** Busy indicator with a polite status role. */
export function Spinner({ size = 20, label = 'در حال بارگذاری…', children }: SpinnerProps) {
  return (
    <span className={styles.status} role="status" aria-live="polite">
      <span className={styles.spinner} style={{ width: size, height: size }} aria-hidden="true" />
      <span className={children ? undefined : 'visually-hidden'}>{children ?? label}</span>
    </span>
  );
}
