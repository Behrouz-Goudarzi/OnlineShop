import type { ReactNode } from 'react';
import { LoaderCircle, Package, ShieldAlert } from 'lucide-react';
import styles from './PageState.module.css';

export function PageLoading({ label = 'در حال بارگذاری…' }: { label?: string }) {
  return (
    <div className={styles.state} role="status" aria-live="polite">
      <LoaderCircle className={styles.spinner} aria-hidden="true" />
      <p>{label}</p>
    </div>
  );
}

export function PageError({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div className={styles.state} role="alert">
      <ShieldAlert aria-hidden="true" />
      <h2>مشکلی پیش آمد</h2>
      <p>{message}</p>
      {onRetry && <button type="button" className="button button-secondary" onClick={onRetry}>تلاش دوباره</button>}
    </div>
  );
}

export function EmptyState({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className={styles.state}>
      <Package aria-hidden="true" />
      <h2>{title}</h2>
      {children && <p>{children}</p>}
    </div>
  );
}

export function ForbiddenPage({ message = 'این بخش برای حساب شما در دسترس نیست.' }: { message?: string }) {
  return (
    <div className={styles.state} role="alert">
      <ShieldAlert aria-hidden="true" />
      <h1>دسترسی مجاز نیست</h1>
      <p>{message}</p>
    </div>
  );
}
