import { lazy, Suspense, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../auth/AuthProvider';
import styles from './SupportLauncher.module.css';

const SupportPage = lazy(() => import('../../pages/SupportPage').then(module => ({ default: module.SupportPage })));

export function SupportLauncher() {
  const dialog = useRef<HTMLDialogElement>(null);
  const trigger = useRef<HTMLButtonElement>(null);
  const [open, setOpen] = useState(false);
  const { status } = useAuth();

  return <>
    <button ref={trigger} type="button" className={`button ${styles.trigger}`} aria-haspopup="dialog"
      onClick={() => { dialog.current?.showModal(); setOpen(true); }}>
      پشتیبانی
    </button>
    <dialog ref={dialog} className={styles.dialog} aria-labelledby="support-dialog-title"
      onClose={() => { setOpen(false); trigger.current?.focus(); }}>
      <header className={styles.header}>
        <h2 id="support-dialog-title">پشتیبانی آنلاین</h2>
        <button type="button" className="button button-secondary" onClick={() => dialog.current?.close()}>بستن</button>
      </header>
      {open && (status === 'authenticated' ?
        <Suspense fallback={<p role="status">در حال بارگذاری…</p>}><SupportPage embedded /></Suspense> :
        status === 'loading' ? <p role="status">در حال بررسی حساب…</p> :
        <Link className="button" to="/login" state={{ from: '/support' }} onClick={() => dialog.current?.close()}>
          ورود برای گفت‌وگو
        </Link>)}
    </dialog>
  </>;
}
