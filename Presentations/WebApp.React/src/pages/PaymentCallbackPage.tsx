import { useEffect, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { errorMessage } from '../api/errors';
import { confirmPayment } from '../api/resources/payments/actions/confirmPayment';
import { getOrder } from '../api/resources/orders/actions/getOrder';
import { clearCompletedPaymentIntent } from '../api/resources/payments/paymentIntent';
import { Seo } from '../components/ui/Seo';
import { Spinner } from '../components/ui/Spinner';
import { useCart } from '../state/CartProvider';

type Phase = 'checking' | 'paid' | 'failed' | 'error';

/**
 * The gateway sends the buyer back here with a token it minted. The page hands that token to the
 * API, which verifies the signature and settles the order; the browser never decides the outcome.
 */
export function PaymentCallbackPage() {
  const { refreshAfterSuccessfulPayment } = useCart();
  const [params] = useSearchParams();
  const token = params.get('token') ?? '';
  const status = params.get('status');
  const signature = params.get('sig');
  const [phase, setPhase] = useState<Phase>('checking');
  const [message, setMessage] = useState<string | null>(null);
  const [orderNumber, setOrderNumber] = useState<string | null>(null);
  // React may run the effect twice in development; the callback must only be sent once.
  const started = useRef(false);

  useEffect(() => {
    if (started.current) return;
    started.current = true;

    if (!token) {
      setPhase('error');
      setMessage('اطلاعات بازگشت از درگاه ناقص است.');
      return;
    }

    confirmPayment(token, status, signature)
      .then(async (result) => {
        void getOrder(result.orderId).then((order) => setOrderNumber(order.orderNumber)).catch(() => undefined);
        if (result.paymentId && (result.status === 'paid' || result.status === 'failed'))
          clearCompletedPaymentIntent(result.paymentId);
        if (result.status === 'paid') {
          setPhase('paid');
          const refreshed = await refreshAfterSuccessfulPayment();
          if (!refreshed) setMessage('پرداخت موفق بود، اما سبد تازه نشد. ممکن است اقلام سفارش قبلی همچنان در سبد باشند؛ سبد را بررسی کنید.');
          return;
        }
        setPhase('failed');
      })
      .catch((failure) => {
        setPhase('error');
        setMessage(failure instanceof TypeError
          ? 'نتیجهٔ پرداخت هنوز مشخص نیست. برای اطلاع از وضعیت، سفارش‌های خود را بررسی کنید.'
          : errorMessage(failure));
      });
  }, [token, status, signature, refreshAfterSuccessfulPayment]);

  if (phase === 'checking') {
    return (
      <section className="state-panel" aria-live="polite">
        <Spinner />
        <h1>در حال تأیید پرداخت</h1>
        <p className="muted">نتیجهٔ درگاه را از سرور می‌گیریم؛ این صفحه را نبندید.</p>
      </section>
    );
  }

  if (phase === 'paid') {
    return (
      <>
        <Seo title="پرداخت موفق | فروشگاه" noIndex />
        <section className="state-panel state-panel-success">
          <h1>پرداخت با موفقیت انجام شد</h1>
          {orderNumber ? <p>شماره سفارش: <strong dir="ltr">{orderNumber}</strong></p> : null}
          <p>سفارش شما ثبت و موجودی آن رزرو شد. وضعیت ارسال را از صفحهٔ سفارش‌ها پیگیری کنید.</p>
          {message ? <p className="inline-error" role="status">{message}</p> : null}
          <div className="hero-actions">
            <Link className="button button-primary" to="/orders">پیگیری سفارش‌ها</Link>
            <Link className="button button-secondary" to="/search">ادامه خرید</Link>
          </div>
        </section>
      </>
    );
  }

  if (phase === 'failed') {
    return (
      <>
        <Seo title="پرداخت ناموفق | فروشگاه" noIndex />
        <section className="state-panel">
          <h1>پرداخت انجام نشد</h1>
          <p>مبلغی از حساب شما کسر نشده است. سفارش شما تا پایان مهلت پرداخت باقی می‌ماند و می‌توانید دوباره تلاش کنید.</p>
          <div className="hero-actions">
            <Link className="button button-primary" to="/orders">تلاش دوباره از سفارش‌ها</Link>
          </div>
        </section>
      </>
    );
  }

  return (
    <section className="state-panel" role="alert">
      <h1>تأیید پرداخت ممکن نشد</h1>
      <p>{message ?? 'ارتباط با درگاه برقرار نشد.'}</p>
      <div className="hero-actions">
        <Link className="button button-primary" to="/orders">بازگشت به سفارش‌ها</Link>
      </div>
    </section>
  );
}
