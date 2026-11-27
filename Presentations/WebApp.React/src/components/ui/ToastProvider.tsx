// skill: toast
// Four kinds (success, error, warning, info), stacked, entering from the inline-end edge
// with a progress bar. The queue never grows past three, and both the timer and the bar
// pause while the toast is hovered or focused. Errors stay until dismissed.
import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { Icon, type IconName } from '../../icons/Icon';
import styles from './ToastProvider.module.css';

export type ToastKind = 'success' | 'error' | 'warning' | 'info';

interface ToastItem {
  id: number;
  kind: ToastKind;
  message: string;
}

interface ToastApi {
  push: (kind: ToastKind, message: string) => void;
}

const ToastContext = createContext<ToastApi | null>(null);

export function useToast(): ToastApi {
  const context = useContext(ToastContext);
  if (!context) throw new Error('useToast must be used inside ToastProvider.');
  return context;
}

const icons: Record<ToastKind, IconName> = {
  success: 'Success',
  error: 'Error',
  warning: 'Info',
  info: 'Info',
};

const kindClass: Record<ToastKind, string | undefined> = {
  success: styles.success,
  error: styles.error,
  warning: styles.warning,
  info: styles.info,
};

/** Auto-dismiss window. Errors are pinned until the shopper closes them. */
const AUTO_DISMISS_MS = 4000;
const MAX_VISIBLE = 3;

export function ToastProvider({ children }: { children: ReactNode }) {
  const [items, setItems] = useState<ToastItem[]>([]);
  const counter = useRef(0);

  const dismiss = useCallback((id: number) => {
    setItems((current) => current.filter((item) => item.id !== id));
  }, []);

  const push = useCallback((kind: ToastKind, message: string) => {
    counter.current += 1;
    const id = counter.current;
    setItems((current) => {
      const next = [...current, { id, kind, message }];
      if (next.length <= MAX_VISIBLE) return next;
      // Drop the oldest dismissible toast first so a pinned error is never evicted.
      const removable = next.findIndex((item) => item.kind !== 'error');
      next.splice(removable >= 0 ? removable : 0, 1);
      return next;
    });
  }, []);

  const api = useMemo<ToastApi>(() => ({ push }), [push]);

  return (
    <ToastContext.Provider value={api}>
      {children}
      <div className={styles.viewport}>
        {items.map((item) => (
          <Toast key={item.id} item={item} onDismiss={dismiss} />
        ))}
      </div>
    </ToastContext.Provider>
  );
}

function Toast({ item, onDismiss }: { item: ToastItem; onDismiss: (id: number) => void }) {
  const [paused, setPaused] = useState(false);
  const persistent = item.kind === 'error';
  const remaining = useRef(AUTO_DISMISS_MS);
  const startedAt = useRef(0);

  useEffect(() => {
    if (persistent) return;

    if (paused) {
      remaining.current = Math.max(0, remaining.current - (Date.now() - startedAt.current));
      return;
    }

    startedAt.current = Date.now();
    const timer = window.setTimeout(() => onDismiss(item.id), remaining.current);
    return () => window.clearTimeout(timer);
  }, [item.id, persistent, paused, onDismiss]);

  return (
    <div
      role={item.kind === 'error' ? 'alert' : 'status'}
      aria-live={item.kind === 'error' ? 'assertive' : 'polite'}
      className={[styles.toast, kindClass[item.kind]].filter(Boolean).join(' ')}
      onMouseEnter={() => setPaused(true)}
      onMouseLeave={() => setPaused(false)}
      onFocus={() => setPaused(true)}
      onBlur={() => setPaused(false)}
    >
      <Icon name={icons[item.kind]} className={styles.icon} size={20} />
      <p className={styles.message}>{item.message}</p>
      <button type="button" aria-label="بستن پیام" className={styles.close} onClick={() => onDismiss(item.id)}>
        <Icon name="Close" size={16} />
      </button>

      {persistent ? null : (
        <span className={styles.progressTrack} aria-hidden="true">
          <span
            className={styles.progressBar}
            style={{
              animationDuration: `${AUTO_DISMISS_MS}ms`,
              animationPlayState: paused ? 'paused' : 'running',
            }}
          />
        </span>
      )}
    </div>
  );
}
