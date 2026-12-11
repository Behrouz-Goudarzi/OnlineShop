import { useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { errorMessage } from '../api/errors';
import { getOrder } from '../api/resources/orders/actions/getOrder';
import { createReturn } from '../api/resources/returns/actions/createReturn';
import { listMyReturns } from '../api/resources/returns/actions/listReturns';
import type { ReturnReasonName } from '../api/resources/returns/types';
import { Button } from '../components/ui/Button';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { FloatingField } from '../components/ui/FloatingField';
import { GlassSelect } from '../components/ui/GlassSelect';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { formatMoney } from '../components/ui/Price';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { parseQuantityInput } from '../lib/quantity';

const reasons: Array<{ value: ReturnReasonName; label: string }> = [
  { value: 'CustomerChangedMind', label: 'انصراف از خرید' },
  { value: 'Defective', label: 'کالای معیوب' },
  { value: 'WrongItem', label: 'کالای اشتباه' },
  { value: 'Damaged', label: 'کالای آسیب‌دیده' },
  { value: 'LateDelivery', label: 'تأخیر در تحویل' },
  { value: 'Other', label: 'سایر' }
];

const evidenceReasons: ReturnReasonName[] = ['Defective', 'WrongItem', 'Damaged'];

/**
 * The customer's return desk. The API decides what is returnable: the seven-day window, the
 * 24-hour damage window, the photo requirement and the per-line proportional refund all live in
 * the returns aggregate, so this page only collects a choice and shows the answer.
 */
export function ReturnsPage() {
  const [searchParams] = useSearchParams();
  const [page] = useState(1);
  const returns = useAsync((signal) => listMyReturns(page, 10, signal), [page]);

  const [orderId, setOrderId] = useState(() => searchParams.get('orderId') ?? '');
  const [reason, setReason] = useState<ReturnReasonName>('CustomerChangedMind');
  const [destination, setDestination] = useState<'Wallet' | 'OriginalGateway'>('Wallet');
  const [note, setNote] = useState('');
  const [photoUrls, setPhotoUrls] = useState('');
  const [quantities, setQuantities] = useState<Record<string, string>>({});
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const order = useAsync((signal) => (orderId ? getOrder(orderId, signal) : Promise.resolve(null)), [orderId]);
  const needsEvidence = evidenceReasons.includes(reason);
  const selectedOrder = order.data?.id === orderId ? order.data : null;

  const returnableLines = useMemo(
    () => (selectedOrder?.lines ?? []).filter((line) => needsEvidence || !line.nonReturnable),
    [selectedOrder, needsEvidence]
  );
  const blockedLines = useMemo(
    () => (selectedOrder?.lines ?? []).filter((line) => !needsEvidence && line.nonReturnable),
    [selectedOrder, needsEvidence]
  );

  const changeOrder = (next: string) => {
    setOrderId(next);
    setQuantities({});
    setNote('');
    setPhotoUrls('');
    setFormError(null);
    setSuccess(null);
  };

  const submit = async () => {
    if (submitting || !selectedOrder || order.loading || order.error) return;
    setFormError(null);
    setSuccess(null);
    if (!orderId.trim()) {
      setFormError('شمارهٔ سفارش را وارد کنید.');
      return;
    }
    const lines = returnableLines.flatMap(({ productId }) => {
      const quantity = parseQuantityInput(quantities[productId] ?? '');
      return quantity === null ? [] : [{ productId, quantity }];
    });
    if (lines.length === 0) {
      setFormError('حداقل یک کالا با مقدار درست انتخاب کنید.');
      return;
    }
    if (needsEvidence && !photoUrls.trim()) {
      setFormError('برای کالای معیوب، اشتباه یا آسیب‌دیده، نشانی تصویر لازم است.');
      return;
    }

    setSubmitting(true);
    try {
      const created = await createReturn({
        orderId: orderId.trim(),
        reason,
        reasonNote: note.trim() || null,
        destination,
        lines,
        photoUrls: photoUrls
          .split(/[\n,]/)
          .map((value) => value.trim())
          .filter(Boolean)
      });
      setSuccess(`درخواست مرجوعی ثبت شد (${created.statusTitle}). نتیجه را از همین صفحه پیگیری کنید.`);
      setQuantities({});
      setNote('');
      setPhotoUrls('');
      returns.reload();
    } catch (failure) {
      setFormError(errorMessage(failure));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <>
      <Seo title="مرجوعی‌ها | فروشگاه" description="ثبت و پیگیری درخواست مرجوعی کالا." noIndex />
      <header className="page-heading">
        <p className="eyebrow">حساب من</p>
        <h1>مرجوعی‌ها</h1>
        <p className="muted">
          تا هفت روز پس از تحویل می‌توانید مرجوعی ثبت کنید. برای کالای معیوب، اشتباه یا آسیب‌دیده، گزارش
          حداکثر ۲۴ ساعت پس از تحویل و همراه با تصویر لازم است.
        </p>
      </header>

      <section className="return-panel" aria-labelledby="new-return-title">
        <h2 id="new-return-title">درخواست جدید</h2>
        <div className="form-stack">
          {order.data?.id === orderId ? (
            <div className="field">
              <span className="field-label">شمارهٔ سفارش</span>
              <output dir="ltr">{order.data.orderNumber}</output>
              <button type="button" className="text-link" disabled={submitting} onClick={() => changeOrder('')}>تغییر سفارش</button>
            </div>
          ) : (
            <FloatingField
              label="شناسهٔ سفارش"
              value={orderId}
              onChange={changeOrder}
              hint="برای انتخاب ساده‌تر، سفارش را از بخش سفارش‌های من باز کنید."
            />
          )}

          {order.loading ? <PageSkeleton rows={2} /> : null}
          {order.error ? <ErrorState message={order.error} onRetry={order.reload} /> : null}

          {selectedOrder ? (
            <>
              <p className="muted">
                وضعیت سفارش: {selectedOrder.statusTitle}
                {selectedOrder.deliveredAt
                  ? ` — تحویل در ${new Date(selectedOrder.deliveredAt).toLocaleDateString('fa-IR')}`
                  : ' — هنوز تحویل نشده است.'}
              </p>
              {returnableLines.length === 0 ? (
                <p className="muted">کالای قابل مرجوعی در این سفارش نیست.</p>
              ) : (
                <ul className="return-lines">
                  {returnableLines.map((line) => (
                    <li key={line.productId}>
                      <span>{line.productName}</span>
                      <span className="muted">
                        خریداری‌شده: {line.quantity.toLocaleString('fa-IR')} — پرداختی: {formatMoney(line.total)}
                      </span>
                      <FloatingField
                        label="مقدار مرجوعی"
                        inputMode="decimal"
                        value={quantities[line.productId] ?? ''}
                        onChange={(next) => setQuantities((current) => ({ ...current, [line.productId]: next }))}
                      />
                    </li>
                  ))}
                </ul>
              )}
              {blockedLines.length > 0 ? (
                <p className="muted">
                  این اقلام برای انصراف از خرید مرجوع نمی‌شوند: {blockedLines.map((line) => line.productName).join('، ')}.
                  در صورت معیوب یا آسیب‌دیده بودن، دلیل مناسب را انتخاب کنید.
                </p>
              ) : null}
            </>
          ) : null}

          <GlassSelect
            label="دلیل مرجوعی"
            value={reason}
            onChange={(value) => setReason(value as ReturnReasonName)}
            options={reasons}
          />
          <GlassSelect
            label="مقصد بازپرداخت"
            value={destination}
            onChange={(value) => setDestination(value as 'Wallet' | 'OriginalGateway')}
            options={[
              { value: 'Wallet', label: 'کیف پول (سریع‌تر)' },
              { value: 'OriginalGateway', label: 'درگاه اصلی (پس از بازرسی)' }
            ]}
          />
          <FloatingField label="توضیح (اختیاری)" value={note} onChange={setNote} />
          {needsEvidence ? (
            <FloatingField
              label="نشانی تصویر مدرک"
              value={photoUrls}
              onChange={setPhotoUrls}
              hint="هر نشانی در یک خط. تصویر را ابتدا از پشتیبانی بارگذاری کنید."
            />
          ) : null}

          {formError ? <p className="inline-error" role="alert">{formError}</p> : null}
          {success ? <p className="inline-note" role="status">{success}</p> : null}

          <Button loading={submitting} disabled={!selectedOrder || order.loading || Boolean(order.error)} onClick={() => void submit()}>
            ثبت درخواست مرجوعی
          </Button>
        </div>
      </section>

      <section className="return-panel" aria-labelledby="my-returns-title">
        <h2 id="my-returns-title">درخواست‌های من</h2>
        {returns.loading ? <PageSkeleton rows={2} /> : null}
        {returns.error ? <ErrorState message={returns.error} onRetry={returns.reload} /> : null}
        {returns.data && returns.data.items.length === 0 ? (
          <EmptyState title="درخواست مرجوعی‌ای ثبت نکرده‌اید." description="اگر کالایی مشکل داشت، از فرم بالا ثبت کنید." />
        ) : null}
        {returns.data && returns.data.items.length > 0 ? (
          <ul className="return-list">
            {returns.data.items.map((item) => (
              <li key={item.id}>
                <div>
                  <strong>{item.reasonTitle}</strong>
                  <span className="muted"> — {new Date(item.requestedAt).toLocaleDateString('fa-IR')}</span>
                </div>
                <div className="muted">
                  {item.status === 'Refunded' ? (
                    <>
                      <span>{'در سابقهٔ مرجوعی ثبت شده است؛ این وضعیت به‌تنهایی واریز وجه را تأیید نمی‌کند.'}</span>
                      {item.totalRefund > 0 ? ` — مبلغ ثبت‌شدهٔ مرجوعی ${formatMoney(item.totalRefund, item.currency)}` : ''}
                    </>
                  ) : (
                    <>
                      {item.statusTitle}
                      {item.totalRefund > 0 ? ` — بازپرداخت ${formatMoney(item.totalRefund, item.currency)}` : ''}
                    </>
                  )}
                </div>
              </li>
            ))}
          </ul>
        ) : null}
      </section>

      <p className="muted">
        سؤالی دارید؟ <Link className="text-link" to="/contact">با پشتیبانی در تماس باشید</Link>.
      </p>
    </>
  );
}
