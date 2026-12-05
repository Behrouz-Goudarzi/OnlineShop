import { useCallback, useEffect, useLayoutEffect, useRef, useState, type FormEvent } from 'react';
import { API_BASE_URL } from '../../api/config';
import { isApiError } from '../../api/errors';
import { getCancellationReceipt, type CancellationReceiptLookupResult } from '../../api/resources/orders/actions/getCancellationReceipt';
import { useAuth, type ReceiptLookupSession } from '../../auth/AuthProvider';
import { inspectCancellationReceiptReference, type CancellationReceiptReferenceContext, type CancellationReceiptReferenceInspection } from './cancellationReceiptReference';
import styles from './OrderFulfilmentPanel.module.css';

type LookupView =
  | { readonly kind: 'loading'; readonly identity: string }
  | { readonly kind: 'result'; readonly identity: string; readonly inspection: CancellationReceiptReferenceInspection }
  | { readonly kind: 'error'; readonly identity: string; readonly message: string };

const unavailableSession: ReceiptLookupSession = Object.freeze({
  status: 'loading', sessionIdentity: null, operatorId: null, impersonating: false
});
const unavailableSessionReader = () => unavailableSession;

function contextIdentity(context: CancellationReceiptReferenceContext): string {
  return JSON.stringify([
    context.apiBaseUrl,
    context.orderId,
    context.session.status,
    context.session.sessionIdentity,
    context.session.operatorId,
    context.session.impersonating
  ]);
}

export function CancellationReceiptLookup({ orderId }: { orderId: string }) {
  let getReceiptLookupSession: () => ReceiptLookupSession;
  try {
    getReceiptLookupSession = useAuth().getReceiptLookupSession;
  } catch (cause) {
    if (!(cause instanceof Error) || cause.message !== 'useAuth must be used inside AuthProvider.') throw cause;
    getReceiptLookupSession = unavailableSessionReader;
  }
  const [referenceText, setReferenceText] = useState('');
  const [view, setView] = useState<LookupView | null>(null);
  const attempt = useRef(0);
  const pending = useRef(false);
  const controller = useRef<AbortController | null>(null);

  const getCurrentContext = useCallback((): CancellationReceiptReferenceContext => ({
    apiBaseUrl: API_BASE_URL,
    orderId,
    session: getReceiptLookupSession()
  }), [getReceiptLookupSession, orderId]);
  const currentContextVersion = contextIdentity(getCurrentContext());
  const referenceOwnerContext = useRef<string | null>(null);
  if (referenceOwnerContext.current === null) referenceOwnerContext.current = currentContextVersion;
  const visibleReferenceText = referenceOwnerContext.current === currentContextVersion ? referenceText : '';

  useLayoutEffect(() => {
    if (referenceOwnerContext.current === currentContextVersion) return;

    attempt.current += 1;
    pending.current = false;
    controller.current?.abort();
    controller.current = null;
    referenceOwnerContext.current = currentContextVersion;
    setReferenceText('');
    setView(null);
  }, [currentContextVersion]);

  useEffect(() => () => {
    attempt.current += 1;
    pending.current = false;
    controller.current?.abort();
  }, []);

  const clearForReferenceChange = (value: string) => {
    const liveContextVersion = contextIdentity(getCurrentContext());
    referenceOwnerContext.current = liveContextVersion;
    setReferenceText(liveContextVersion === currentContextVersion ? value : '');
    attempt.current += 1;
    pending.current = false;
    controller.current?.abort();
    controller.current = null;
    setView(null);
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    const liveContextVersion = contextIdentity(getCurrentContext());
    if (referenceOwnerContext.current !== liveContextVersion || currentContextVersion !== liveContextVersion) {
      attempt.current += 1;
      pending.current = false;
      controller.current?.abort();
      controller.current = null;
      referenceOwnerContext.current = liveContextVersion;
      setReferenceText('');
      setView(null);
      return;
    }
    if (pending.current) return;

    const requestIdentity = JSON.stringify([orderId, liveContextVersion, visibleReferenceText]);
    const attemptId = ++attempt.current;
    pending.current = true;
    const requestController = new AbortController();
    controller.current = requestController;
    setView({ kind: 'loading', identity: requestIdentity });

    try {
      let reference: unknown;
      try {
        reference = JSON.parse(visibleReferenceText);
      } catch {
        reference = undefined;
      }

      const inspection = await inspectCancellationReceiptReference(
        reference,
        getCurrentContext,
        (lookupOrderId, requestKey, expectedOperationId) =>
          getCancellationReceipt(lookupOrderId, requestKey, expectedOperationId, requestController.signal)
      );
      if (attempt.current === attemptId && contextIdentity(getCurrentContext()) === liveContextVersion) {
        setView({ kind: 'result', identity: requestIdentity, inspection });
      }
    } catch (cause) {
      if (attempt.current === attemptId && contextIdentity(getCurrentContext()) === liveContextVersion) {
        setView({
          kind: 'error',
          identity: requestIdentity,
          message: isApiError(cause) && cause.status === 401
            ? 'نشست معتبر نیست؛ دوباره وارد شوید و استعلام را تکرار کنید.'
            : 'استعلام رسید انجام نشد؛ وضعیت عملیات نامشخص است و بررسی دستی لازم است.'
        });
      }
    } finally {
      if (attempt.current === attemptId) {
        pending.current = false;
        controller.current = null;
      }
    }
  };

  const activeView = view?.identity === JSON.stringify([orderId, currentContextVersion, visibleReferenceText]) ? view : null;

  return (
    <section className={styles.inline} aria-labelledby="cancellation-receipt-lookup-title">
      <h3 id="cancellation-receipt-lookup-title" className={styles.title}>استعلام رسید لغو</h3>
      <p className={styles.hint}>
        این بخش فقط رسید موجود را می‌خواند و نتیجهٔ استعلام مجوز لغو یا بازپرداخت نیست.
      </p>
      <form className={styles.inline} onSubmit={(event) => { void submit(event); }}>
        <label htmlFor="cancellation-receipt-reference">مرجع کامل رسید (JSON نسخه‌دار)</label>
        <textarea
          id="cancellation-receipt-reference"
          value={visibleReferenceText}
          onChange={(event) => clearForReferenceChange(event.target.value)}
          rows={4}
          autoComplete="off"
          spellCheck={false}
          dir="ltr"
        />
        <button type="submit" className="button button-secondary" disabled={activeView?.kind === 'loading'}>
          استعلام رسید
        </button>
      </form>
      {activeView?.kind === 'loading' && <p className={styles.hint} role="status">در حال استعلام رسید…</p>}
      {activeView?.kind === 'error' && <p className={styles.error} role="alert">{activeView.message}</p>}
      {activeView?.kind === 'result' && activeView.inspection.kind === 'manual_review_required' && (
        <p className={styles.error} role="alert">مرجع یا زمینهٔ فعلی قابل تأیید نیست؛ بررسی دستی لازم است.</p>
      )}
      {activeView?.kind === 'result' && activeView.inspection.kind === 'observed' && (
        <ReceiptObservation observation={activeView.inspection.observation} />
      )}
    </section>
  );
}

function ReceiptObservation({ observation }: { observation: CancellationReceiptLookupResult }) {
  if (observation.kind === 'not_found') {
    return <p className={styles.error} role="alert">رسیدی با این مرجع قابل مشاهده نیست؛ این پاسخ ثابت نمی‌کند لغو انجام نشده است.</p>;
  }
  if (observation.kind === 'needs_review') {
    return <p className={styles.error} role="alert">شناسهٔ عملیات رسید با مرجع هم‌خوان نیست؛ بررسی دستی لازم است.</p>;
  }

  return (
    <div className={styles.inline} role="status">
      <p>رسید ثبت لغو را تأیید می‌کند.</p>
      <p>
        {observation.restockConfirmation === 'confirmed'
          ? 'رسید تأیید گردش انبار را نشان می‌دهد.'
          : 'تأیید گردش انبار در این رسید نامشخص است؛ این مورد به معنی انجام‌نشدن گردش نیست.'}
      </p>
    </div>
  );
}
