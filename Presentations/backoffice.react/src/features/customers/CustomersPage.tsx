import { useCallback, useEffect, useState } from 'react';
import { Download, Eye, EyeOff, RefreshCw, ShieldCheck, UserRound } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { anonymizePrivacyCustomer } from '../../api/resources/privacy/actions/anonymizePrivacyCustomer';
import { exportPrivacyCustomer } from '../../api/resources/privacy/actions/exportPrivacyCustomer';
import { getPrivacyCustomer } from '../../api/resources/privacy/actions/getPrivacyCustomer';
import { listPrivacyCustomers } from '../../api/resources/privacy/actions/listPrivacyCustomers';
import { revealPrivacyCustomer } from '../../api/resources/privacy/actions/revealPrivacyCustomer';
import type { PrivacyCustomer, PrivacyCustomerDetail, RevealedCustomerDetail } from '../../api/resources/privacy/types';
import { Badge, Button, ConfirmDialog, DataTable, Drawer, TextField, type Column } from '../../components/ds';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { useAuth } from '../../auth/AuthProvider';
import { formatNumber } from '../../lib/format';
import { saveBlob } from '../../lib/download';

const pageSize = 50;

function idempotencyKey(): string {
  return typeof crypto !== 'undefined' && 'randomUUID' in crypto ? crypto.randomUUID() : `${Date.now()}-${Math.random()}`;
}

function errorText(cause: unknown, fallback: string): string {
  return cause instanceof Error && cause.message ? cause.message : fallback;
}

export function CustomersPage() {
  const { notify } = useToast();
  const auth = useAuth();
  const { user } = auth;
  const navigate = useNavigate();
  const isAdmin = user?.roles.some((role) => role.toLowerCase() === 'admin') ?? false;
  const [customers, setCustomers] = useState<PrivacyCustomer[]>([]);
  const [search, setSearch] = useState('');
  const [query, setQuery] = useState('');
  const [page, setPage] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [selected, setSelected] = useState<PrivacyCustomer | null>(null);
  const [detail, setDetail] = useState<PrivacyCustomerDetail | RevealedCustomerDetail | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [revealed, setRevealed] = useState(false);
  const [busy, setBusy] = useState(false);
  const [confirmAnonymize, setConfirmAnonymize] = useState(false);
  const [confirmImpersonate, setConfirmImpersonate] = useState(false);

  useEffect(() => {
    const timer = window.setTimeout(() => { setPage(0); setQuery(search.trim()); }, 250);
    return () => window.clearTimeout(timer);
  }, [search]);

  const reload = useCallback(() => setRefreshKey((key) => key + 1), []);
  useEffect(() => {
    const controller = new AbortController();
    setLoading(true); setError(null);
    listPrivacyCustomers({ search: query || undefined, skip: page * pageSize, take: pageSize }, controller.signal)
      .then(setCustomers)
      .catch((cause) => { if (!(cause instanceof DOMException && cause.name === 'AbortError')) setError(errorText(cause, 'بارگذاری فهرست کاربران انجام نشد.')); })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [query, page, refreshKey]);

  async function openCustomer(customer: PrivacyCustomer) {
    setSelected(customer); setDetail(null); setRevealed(false); setDetailLoading(true);
    try { setDetail(await getPrivacyCustomer(customer.id)); }
    catch (cause) { notify(errorText(cause, 'جزئیات مشتری بارگذاری نشد.'), 'error'); }
    finally { setDetailLoading(false); }
  }

  async function reveal() {
    if (!selected || !isAdmin) return;
    setBusy(true);
    try { setDetail(await revealPrivacyCustomer(selected.id)); setRevealed(true); notify('دسترسی به اطلاعات حساس در ردپای حسابرسی ثبت شد.', 'success'); }
    catch (cause) { notify(errorText(cause, 'نمایش اطلاعات حساس انجام نشد.'), 'error'); }
    finally { setBusy(false); }
  }

  async function exportData() {
    if (!selected || !isAdmin) return;
    setBusy(true);
    try { saveBlob(await exportPrivacyCustomer(selected.id), `customer-${selected.id}.json`); notify('نسخهٔ داده‌های مشتری دریافت شد.', 'success'); }
    catch (cause) { notify(errorText(cause, 'خروجی داده آماده نشد.'), 'error'); }
    finally { setBusy(false); }
  }

  async function anonymize() {
    if (!selected || !isAdmin) return;
    setBusy(true);
    try {
      await anonymizePrivacyCustomer(selected.id, idempotencyKey());
      notify('اطلاعات شناسایی مشتری ناشناس شد.', 'success');
      setConfirmAnonymize(false); setSelected(null); setDetail(null); reload();
    } catch (cause) { notify(errorText(cause, 'ناشناس‌سازی مشتری انجام نشد.'), 'error'); }
    finally { setBusy(false); }
  }

  async function beginImpersonation() {
    if (!selected || !isAdmin) return;
    setBusy(true);
    try {
      await auth.startImpersonation(selected.id);
      setConfirmImpersonate(false);
      navigate('/impersonation');
    } catch (cause) {
      notify(errorText(cause, 'نشست مشاهدهٔ نمایشی آغاز نشد.'), 'error');
    } finally {
      setBusy(false);
    }
  }

  const columns: Column<PrivacyCustomer>[] = [
    { key: 'customer', header: 'مشتری', sortValue: (row) => row.displayName, render: (row) => <span className="ds-inline-icon"><UserRound size={18} aria-hidden="true" /><strong>{row.displayName || 'بدون نام نمایشی'}</strong></span> },
    { key: 'email', header: 'ایمیل ماسک‌شده', render: (row) => <span dir="ltr">{row.email}</span> },
    { key: 'addresses', header: 'نشانی‌ها', align: 'end', sortValue: (row) => row.addressCount, render: (row) => formatNumber(row.addressCount) },
    { key: 'status', header: 'وضعیت', render: (row) => <Badge tone={row.isActive ? 'success' : 'danger'}>{row.isActive ? 'فعال' : 'غیرفعال'}</Badge> },
    { key: 'actions', header: 'جزئیات', render: (row) => <Button size="sm" onClick={() => void openCustomer(row)} icon={<Eye size={15} aria-hidden="true" />}>مشاهده</Button> }
  ];

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>مشتریان</h1>
          <p>اطلاعات تماس به‌صورت ماسک‌شده نمایش داده می‌شود؛ مشاهدهٔ مقدار واقعی فقط برای مدیر و با ثبت حسابرسی انجام می‌شود.</p>
        </div>
        <Button onClick={reload} icon={<RefreshCw size={17} aria-hidden="true" />}>به‌روزرسانی</Button>
      </header>

      <section className="ds-callout" aria-label="حریم خصوصی مشتریان">
        <ShieldCheck aria-hidden="true" />
        <div><strong>دسترسی به دادهٔ شخصی کنترل‌شده است.</strong><p>فهرست و نشانی‌ها ماسک هستند. عملیات نمایش کامل، خروجی و ناشناس‌سازی برای نقش مدیر ثبت می‌شوند.</p></div>
      </section>

      <div className="ds-toolbar">
        <TextField label="جست‌وجوی مشتری" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="نام یا ایمیل" />
        <span className="ds-toolbar__spacer">{formatNumber(customers.length)} نتیجه در این صفحه</span>
      </div>

      {error ? <PageError message={error} onRetry={reload} /> : loading ? <PageLoading label="در حال بارگذاری مشتریان…" /> : (
        <DataTable
          columns={columns}
          rows={customers}
          rowKey={(row) => row.id}
          caption="فهرست مشتریان با اطلاعات ماسک‌شده"
          empty={<EmptyState title="مشتری‌ای پیدا نشد">عبارت جست‌وجو را تغییر دهید.</EmptyState>}
        />
      )}

      <nav className="ds-pagination" aria-label="صفحه‌های مشتریان">
        <Button disabled={page === 0 || loading} onClick={() => setPage((value) => Math.max(0, value - 1))}>صفحهٔ قبل</Button>
        <span>صفحهٔ {formatNumber(page + 1)}</span>
        <Button disabled={loading || customers.length < pageSize} onClick={() => setPage((value) => value + 1)}>صفحهٔ بعد</Button>
      </nav>

      <Drawer
        open={Boolean(selected)}
        title="جزئیات مشتری"
        onClose={() => { setSelected(null); setDetail(null); setRevealed(false); }}
      >
        {detailLoading ? <PageLoading label="در حال بارگذاری جزئیات…" /> : detail ? <div className="ds-stack">
          <section className="ds-card ds-card--inset">
            <h3>{detail.displayName || 'بدون نام نمایشی'}</h3>
            <p><span>ایمیل</span><b dir="ltr">{detail.email}</b></p>
            <p><span>تلفن</span><b dir="ltr">{detail.phoneNumber || 'ثبت نشده'}</b></p>
            <Badge tone={detail.isActive ? 'success' : 'danger'}>{detail.isActive ? 'حساب فعال' : 'حساب غیرفعال'}</Badge>
          </section>
          <div><h3 className="ds-card__title">نشانی‌ها</h3>{detail.addresses.length ? detail.addresses.map((address, index) => <article className="ds-card ds-card--inset" key={address.id ?? `${address.city}-${index}`}>
            <strong>{address.receiverName}</strong>{address.isDefault && <Badge tone="info">پیش‌فرض</Badge>}
            <p>{address.province}، {address.city}</p><p>{address.line1 ?? 'نشانی محفوظ است'}</p>
            <p><span>تلفن تحویل‌گیرنده:</span> <b dir="ltr">{address.phone ?? 'محفوظ'}</b></p>
            {revealed && address.postalCode && <p><span>کد پستی:</span> <b dir="ltr">{address.postalCode}</b></p>}
          </article>) : <EmptyState title="نشانی ثبت نشده است" />}</div>
          {revealed && <p className="ds-callout" role="status"><EyeOff size={17} aria-hidden="true" /> اطلاعات کامل با ثبت رویداد حسابرسی نمایش داده شده است.</p>}
          {isAdmin && <div className="ds-stack">
            <Button onClick={() => void reveal()} loading={busy} icon={<Eye size={17} aria-hidden="true" />}>{revealed ? 'بارگذاری دوبارهٔ اطلاعات کامل' : 'نمایش اطلاعات کامل'}</Button>
            <Button onClick={() => void exportData()} loading={busy} icon={<Download size={17} aria-hidden="true" />}>دریافت خروجی داده</Button>
            <Button onClick={() => setConfirmImpersonate(true)} disabled={busy}>شروع مشاهدهٔ فقط‌خواندنی حساب</Button>
            <Button variant="danger" onClick={() => setConfirmAnonymize(true)} disabled={busy}>ناشناس‌سازی حساب</Button>
          </div>}
          {!isAdmin && <p className="ds-hint">برای عملیات داده‌های شخصی، دسترسی مدیر لازم است.</p>}
        </div> : <EmptyState title="جزئیات در دسترس نیست" />}
      </Drawer>

      <ConfirmDialog
        open={confirmAnonymize}
        title="ناشناس‌سازی حساب مشتری؟"
        description="اطلاعات شناسایی و نشانی‌ها پاک می‌شوند و نشست‌های فعال باطل خواهند شد. این کار بازگشت‌پذیر نیست. سوابق مالی لازم برای حسابداری باقی می‌مانند."
        confirmLabel="ناشناس‌سازی حساب"
        requireText="ناشناس‌سازی"
        loading={busy}
        onClose={() => setConfirmAnonymize(false)}
        onConfirm={() => void anonymize()}
      />
      <ConfirmDialog
        open={confirmImpersonate}
        title="مشاهدهٔ حساب مشتری؟"
        description="پنل برای مدت کوتاه با نشست فقط‌خواندنی این حساب باز می‌شود. هر عملیات تغییردهنده در API رد می‌شود و برای بازگشت باید نشست مدیر را بازیابی کنید."
        confirmLabel="شروع مشاهده"
        tone="primary"
        loading={busy}
        onClose={() => setConfirmImpersonate(false)}
        onConfirm={() => void beginImpersonation()}
      />
    </div>
  );
}
