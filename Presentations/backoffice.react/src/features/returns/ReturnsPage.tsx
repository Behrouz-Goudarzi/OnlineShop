import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Check, PackageCheck, RefreshCw, X } from 'lucide-react';
import { decideReturn, type ReturnDecision } from '../../api/resources/returns/actions/decideReturn';
import { getReturn } from '../../api/resources/returns/actions/getReturn';
import { listReturns } from '../../api/resources/returns/actions/listReturns';
import { requestReturnRefund } from '../../api/resources/returns/actions/requestReturnRefund';
import { refundReturn } from '../../api/resources/returns/actions/refundReturn';
import type { ReturnItem } from '../../api/resources/returns/types';
import { Badge, Button, Card, DataTable, Modal, SelectField, TextAreaField, TextField, type Column } from '../../components/ds';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { formatMoney } from '../../lib/format';
import { mediaUrl } from '../../lib/mediaUrl';

const pageSize = 20;

const statusTones: Record<string, 'neutral' | 'success' | 'warning' | 'danger' | 'info'> = {
  Requested: 'warning',
  Approved: 'info',
  Inspected: 'info',
  Refunded: 'success',
  Rejected: 'danger',
  Canceled: 'neutral'
};

const statusOptions = [
  { value: '', label: 'همهٔ وضعیت‌ها' },
  { value: 'Requested', label: 'ثبت‌شده' },
  { value: 'Approved', label: 'تأییدشده' },
  { value: 'Inspected', label: 'بازرسی‌شده' },
  { value: 'Refunded', label: 'ثبت‌شده در سابقه' },
  { value: 'Rejected', label: 'ردشده' },
  { value: 'Canceled', label: 'لغوشده' }
];

function statusLabel(item: ReturnItem): string {
  return item.status === 'Refunded' ? 'ثبت‌شده در سابقه؛ نتیجهٔ مالی تطبیق‌نشده' : item.statusTitle;
}

/**
 * The RMA queue: SLA age first, then the single next action for the selected return.
 * Every decision goes through the API state machine, so an illegal jump shows up as a 409 with
 * a readable message instead of silently changing the row.
 */
export function ReturnsPage() {
  const { notify } = useToast();
  const [items, setItems] = useState<ReturnItem[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [status, setStatus] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  const [selected, setSelected] = useState<ReturnItem | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [note, setNote] = useState('');
  const [approvedAmount, setApprovedAmount] = useState('');
  const [busy, setBusy] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [refundRequestStatus, setRefundRequestStatus] = useState<string | null>(null);
  const detailRequestId = useRef(0);

  const reload = useCallback(() => setRefreshKey((key) => key + 1), []);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listReturns({ page, pageSize, status: status || undefined }, controller.signal)
      .then((result) => {
        setItems(result.items);
        setTotalCount(result.totalCount);
      })
      .catch((cause: unknown) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error ? cause.message : 'دریافت فهرست مرجوعی‌ها ناموفق بود.');
      })
      .finally(() => setLoading(false));
    return () => controller.abort();
  }, [page, status, refreshKey]);

  const openDetail = useCallback(async (item: ReturnItem) => {
    const requestId = ++detailRequestId.current;
    setSelected(item);
    setNote(item.decisionNote ?? '');
    setApprovedAmount('');
    setActionError(null);
    setRefundRequestStatus(null);
    setDetailLoading(true);
    try {
      const result = await getReturn(item.id);
      if (requestId === detailRequestId.current && result.id === item.id) setSelected(result);
    } catch (cause) {
      if (requestId === detailRequestId.current) {
        setActionError(cause instanceof Error ? cause.message : 'دریافت جزئیات ناموفق بود.');
      }
    } finally {
      if (requestId === detailRequestId.current) setDetailLoading(false);
    }
  }, []);

  const runRefundRequest = useCallback(async () => {
    if (!selected) return;
    setBusy('request-refund');
    setActionError(null);
    setRefundRequestStatus(null);
    try {
      const result = await requestReturnRefund(selected.id, `return-${selected.id}-${crypto.randomUUID()}`);
      setRefundRequestStatus(`درخواست مالی ثبت شد؛ وضعیت ثبت‌شده: ${result.status}.`);
      reload();
    } catch (cause) {
      setActionError(cause instanceof Error ? cause.message : 'ثبت درخواست بازپرداخت ناموفق بود.');
    } finally {
      setBusy(null);
    }
  }, [reload, selected]);

  const runRefundFinalization = useCallback(async () => {
    if (!selected) return;
    setBusy('finalize-refund');
    setActionError(null);
    try {
      const updated = await refundReturn(selected.id, `return-finalize-${selected.id}-${crypto.randomUUID()}`);
      setSelected(updated);
      notify('مرجوعی با شاهد مالی ثبت‌شده نهایی شد.', 'success');
      reload();
    } catch (cause) {
      setActionError(cause instanceof Error ? cause.message : 'نهایی‌سازی مرجوعی ناموفق بود.');
    } finally {
      setBusy(null);
    }
  }, [notify, reload, selected]);

  const runDecision = useCallback(
    async (decision: ReturnDecision) => {
      if (!selected) return;
      setBusy(decision);
      setActionError(null);
      try {
        const amount = approvedAmount.trim() ? Number(approvedAmount) : null;
        const updated = await decideReturn(selected.id, decision, {
          note: note.trim() || null,
          approvedLinesAmount: Number.isFinite(amount) ? amount : null
        });
        setSelected(updated);
        notify(`وضعیت مرجوعی به «${updated.statusTitle}» تغییر کرد.`, 'success');
        reload();
      } catch (cause) {
        setActionError(cause instanceof Error ? cause.message : 'تغییر وضعیت ناموفق بود.');
      } finally {
        setBusy(null);
      }
    },
    [approvedAmount, note, notify, reload, selected]
  );

  const columns = useMemo<Column<ReturnItem>[]>(
    () => [
      {
        key: 'order',
        header: 'سفارش',
        sortValue: (row) => row.orderId,
        render: (row) => <code className="ds-mono">{row.orderId.slice(0, 8)}</code>
      },
      { key: 'reason', header: 'دلیل', sortValue: (row) => row.reasonTitle, render: (row) => row.reasonTitle },
      {
        key: 'status',
        header: 'وضعیت',
        sortValue: (row) => row.status,
        render: (row) => <Badge tone={statusTones[row.status] ?? 'neutral'}>{statusLabel(row)}</Badge>
      },
      {
        key: 'age',
        header: 'عمر (روز)',
        align: 'end',
        sortValue: (row) => row.ageDays,
        render: (row) => (
          <span className={row.ageDays >= 3 && row.status === 'Requested' ? 'ds-text-danger' : undefined}>
            {row.ageDays.toLocaleString('fa-IR')}
          </span>
        )
      },
      {
        key: 'refund',
        header: 'مبلغ بازپرداخت',
        align: 'end',
        sortValue: (row) => row.totalRefund,
        render: (row) => (row.totalRefund > 0 ? formatMoney(row.totalRefund) : '—')
      },
      {
        key: 'actions',
        header: '',
        align: 'end',
        render: (row) => (
          <Button variant="ghost" onClick={() => void openDetail(row)}>
            بررسی
          </Button>
        )
      }
    ],
    [openDetail]
  );

  const canApprove = selected?.status === 'Requested';
  const canInspect = selected?.status === 'Approved';
  const canCancel = selected?.status === 'Requested' || selected?.status === 'Approved';

  return (
    <div className="ds-stack">
      <div className="ds-page-heading">
        <div>
          <h1>مرجوعی‌ها (RMA)</h1>
          <p className="ds-muted">
            درخواست‌ها به ترتیب قدیمی‌ترین بررسی می‌شوند. مهلت مرجوعی هفت روز از تحویل است و کالای معیوب باید
            حداکثر ۲۴ ساعت با تصویر گزارش شود.
          </p>
        </div>
        <div className="ds-row-actions">
          <Button variant="secondary" onClick={reload} disabled={loading}>
            <RefreshCw size={16} aria-hidden /> به‌روزرسانی
          </Button>
        </div>
      </div>

      <Card variant="glass">
        <div className="ds-filters">
          <SelectField label="وضعیت" value={status} onChange={(event) => { setStatus(event.target.value); setPage(1); }}>
            {statusOptions.map((option) => (
              <option key={option.value} value={option.value}>{option.label}</option>
            ))}
          </SelectField>
        </div>
      </Card>

      {error ? (
        <PageError message={error} onRetry={reload} />
      ) : (
        <Card variant="glass">
          <DataTable
            caption="فهرست درخواست‌های مرجوعی"
            columns={columns}
            rows={items}
            rowKey={(row) => row.id}
            loading={loading}
            initialSort={{ key: 'age', direction: 'desc' }}
            empty={<EmptyState title="درخواست مرجوعی‌ای ثبت نشده است." />}
          />
          <div className="ds-row-actions ds-pager">
            <Button variant="ghost" disabled={page <= 1} onClick={() => setPage((value) => Math.max(1, value - 1))}>
              قبلی
            </Button>
            <span className="ds-muted">
              صفحهٔ {page.toLocaleString('fa-IR')} از {Math.max(1, Math.ceil(totalCount / pageSize)).toLocaleString('fa-IR')}
            </span>
            <Button
              variant="ghost"
              disabled={page * pageSize >= totalCount}
              onClick={() => setPage((value) => value + 1)}
            >
              بعدی
            </Button>
          </div>
        </Card>
      )}

      <Modal
        open={selected !== null}
        onClose={() => { detailRequestId.current += 1; setSelected(null); setDetailLoading(false); }}
        title={selected ? `مرجوعی سفارش ${selected.orderId.slice(0, 8)}` : 'مرجوعی'}
      >
        {selected ? (
          <div className="ds-stack">
            {detailLoading ? <PageLoading /> : null}
            <div className="ds-kv">
              <span>وضعیت</span>
              <strong>{statusLabel(selected)}</strong>
              <span>دلیل</span>
              <strong>{selected.reasonTitle}</strong>
              <span>مقصد بازپرداخت</span>
              <strong>{selected.destination === 'Wallet' ? 'کیف پول' : 'درگاه اصلی'}</strong>
              <span>مبلغ اقلام</span>
              <strong>{formatMoney(selected.refundAmount)}</strong>
              <span>هزینهٔ ارسال برگشتی</span>
              <strong>{formatMoney(selected.shippingRefund)}</strong>
              <span>جمع بازپرداخت</span>
              <strong>{formatMoney(selected.totalRefund)}</strong>
            </div>

            {selected.reasonNote ? <p className="ds-muted">یادداشت مشتری: {selected.reasonNote}</p> : null}
            {selected.status === 'Refunded' ? (
              <p className="ds-muted" role="status">
                این وضعیت از سابقهٔ مرجوعی است؛ نتیجهٔ مالی به این درخواست قابل انتساب نیست.
              </p>
            ) : null}

            <table className="ds-table">
              <caption className="ds-visually-hidden">اقلام مرجوعی</caption>
              <thead>
                <tr>
                  <th scope="col">کالا</th>
                  <th scope="col">مرجوعی</th>
                  <th scope="col">خریداری</th>
                  <th scope="col">سهم بازپرداخت</th>
                </tr>
              </thead>
              <tbody>
                {selected.lines.map((line) => (
                  <tr key={line.productId}>
                    <td>{line.productName}</td>
                    <td>{line.quantity.toLocaleString('fa-IR')}</td>
                    <td>{line.boughtQuantity.toLocaleString('fa-IR')}</td>
                    <td>{formatMoney(line.refundableAmount)}</td>
                  </tr>
                ))}
              </tbody>
            </table>

            {selected.photoUrls.length > 0 ? (
              <div className="ds-row-actions">
                {selected.photoUrls.map((url) => (
                  <a key={url} href={mediaUrl(url)} target="_blank" rel="noreferrer" className="ds-thumb">
                    <img src={mediaUrl(url)} alt="تصویر مدرک مرجوعی" loading="lazy" width={96} height={96} />
                  </a>
                ))}
              </div>
            ) : null}

            {actionError ? <PageError message={actionError} /> : null}
            {refundRequestStatus ? <p className="ds-muted" role="status">{refundRequestStatus}</p> : null}

            <TextAreaField
              label="یادداشت بررسی"
              hint="برای رد کردن، نوشتن دلیل الزامی است."
              value={note}
              onChange={(event) => setNote(event.target.value)}
            />
            {canInspect ? (
              <TextField
                label="مبلغ تأییدشدهٔ اقلام (ریال)"
                hint="خالی بگذارید تا کل مبلغ اقلام تأیید شود. هرگز از مبلغ پرداختی بیشتر نمی‌شود."
                inputMode="numeric"
                value={approvedAmount}
                onChange={(event) => setApprovedAmount(event.target.value)}
              />
            ) : null}

            <div className="ds-row-actions">
              {canApprove ? (
                <Button onClick={() => void runDecision('approve')} loading={busy === 'approve'}>
                  <Check size={16} aria-hidden /> تأیید
                </Button>
              ) : null}
              {canApprove ? (
                <Button variant="danger" onClick={() => void runDecision('reject')} loading={busy === 'reject'}>
                  <X size={16} aria-hidden /> رد
                </Button>
              ) : null}
              {canInspect ? (
                <Button onClick={() => void runDecision('inspect')} loading={busy === 'inspect'}>
                  <PackageCheck size={16} aria-hidden /> ثبت بازرسی
                </Button>
              ) : null}
              {selected.status === 'Inspected' ? (
                <>
                  <Button variant="secondary" onClick={() => void runRefundRequest()} loading={busy === 'request-refund'}>
                    درخواست بازپرداخت
                  </Button>
                  <Button onClick={() => void runRefundFinalization()} loading={busy === 'finalize-refund'}>
                    نهایی‌سازی با شاهد مالی
                  </Button>
                  <p className="ds-muted">
                    نهایی‌سازی فقط نتیجهٔ ثبت‌شده را می‌خواند و در نبود شاهد، بازپرداختی آغاز نمی‌کند.
                  </p>
                </>
              ) : null}
              {canCancel ? (
                <Button variant="ghost" onClick={() => void runDecision('cancel')} loading={busy === 'cancel'}>
                  لغو درخواست
                </Button>
              ) : null}
            </div>
          </div>
        ) : null}
      </Modal>
    </div>
  );
}
