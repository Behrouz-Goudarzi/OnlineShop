import { useCallback, useEffect, useState } from 'react';
import { Gift, RefreshCw, Send, WalletCards } from 'lucide-react';
import { adjustCustomerLoyalty } from '../../api/resources/loyalty/actions/adjustCustomerLoyalty';
import { changeGiftCardStatus } from '../../api/resources/loyalty/actions/changeGiftCardStatus';
import { getAbandonedCartReport } from '../../api/resources/loyalty/actions/getAbandonedCartReport';
import { getCustomerLoyalty } from '../../api/resources/loyalty/actions/getCustomerLoyalty';
import { getCustomerWallet } from '../../api/resources/loyalty/actions/getCustomerWallet';
import { issueGiftCard } from '../../api/resources/loyalty/actions/issueGiftCard';
import { listAbandonedCarts } from '../../api/resources/loyalty/actions/listAbandonedCarts';
import { listGiftCards } from '../../api/resources/loyalty/actions/listGiftCards';
import { listReferrals } from '../../api/resources/loyalty/actions/listReferrals';
import { moveWallet } from '../../api/resources/loyalty/actions/moveWallet';
import { remindAbandonedCart } from '../../api/resources/loyalty/actions/remindAbandonedCart';
import type { AbandonedCartItem, AbandonedCartReport, GiftCardItem, LoyaltyView, ReferralItem, WalletView } from '../../api/resources/loyalty/types';
import { Badge, Button, Card, DataTable, SelectField, Tabs, TextField, type Column, type ToastTone } from '../../components/ds';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { formatMoney, formatNumber } from '../../lib/format';

type PanelId = 'wallet' | 'gift-cards' | 'points' | 'referrals' | 'abandoned';
const panels: Array<{ id: PanelId; label: string }> = [
  { id: 'wallet', label: 'کیف پول' },
  { id: 'gift-cards', label: 'کارت هدیه' },
  { id: 'points', label: 'امتیاز مشتری' },
  { id: 'referrals', label: 'معرفی دوستان' },
  { id: 'abandoned', label: 'سبدهای رهاشده' }
];

function idempotencyKey(): string {
  return typeof crypto !== 'undefined' && 'randomUUID' in crypto ? crypto.randomUUID() : `${Date.now()}-${Math.random()}`;
}

function errorText(cause: unknown, fallback: string): string {
  return cause instanceof Error && cause.message ? cause.message : fallback;
}

function dateText(value: string | null): string {
  if (!value) return 'بدون تاریخ';
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : new Intl.DateTimeFormat('fa-IR', { dateStyle: 'medium', timeZone: 'Asia/Tehran' }).format(date);
}

export function LoyaltyPage() {
  const { notify } = useToast();
  const [active, setActive] = useState<PanelId>('wallet');
  const [refreshKey, setRefreshKey] = useState(0);
  const refresh = useCallback(() => setRefreshKey((value) => value + 1), []);
  const tabContent = {
    wallet: <WalletPanel notify={notify} refreshKey={refreshKey} />,
    'gift-cards': <GiftCardsPanel notify={notify} refreshKey={refreshKey} />,
    points: <PointsPanel notify={notify} />,
    referrals: <ReferralsPanel refreshKey={refreshKey} />,
    abandoned: <AbandonedPanel notify={notify} refreshKey={refreshKey} />
  };

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>وفاداری مشتریان</h1>
          <p>کیف پول، کارت هدیه، امتیازها، معرفی دوستان و بازیابی سبد خرید را از یک میز کار مدیریت کنید.</p>
        </div>
        <Button onClick={refresh} icon={<RefreshCw size={17} aria-hidden="true" />}>به‌روزرسانی</Button>
      </header>
      <Tabs
        label="بخش‌های وفاداری مشتریان"
        activeId={active}
        onChange={(id) => setActive(id as PanelId)}
        items={panels.map((item) => ({ ...item, content: tabContent[item.id] }))}
      />
    </div>
  );
}

function WalletPanel({ notify, refreshKey }: { notify: (message: string, kind?: ToastTone) => void; refreshKey: number }) {
  const [userId, setUserId] = useState('');
  const [wallet, setWallet] = useState<WalletView | null>(null);
  const [loading, setLoading] = useState(false);
  const [busy, setBusy] = useState(false);
  const [amount, setAmount] = useState('');
  const [reason, setReason] = useState('');
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async (signal?: AbortSignal) => {
    if (!userId.trim()) return;
    setLoading(true); setError(null);
    try { setWallet(await getCustomerWallet(userId.trim(), signal)); }
    catch (cause) { if (!(cause instanceof DOMException && cause.name === 'AbortError')) setError(errorText(cause, 'کیف پول بارگذاری نشد.')); }
    finally { if (!signal?.aborted) setLoading(false); }
  }, [userId]);

  useEffect(() => { if (refreshKey && wallet) void load(); }, [refreshKey]);

  async function move(kind: 'credit' | 'debit') {
    const value = Number(amount);
    if (!wallet || !userId.trim() || !Number.isFinite(value) || value <= 0 || !reason.trim()) {
      setError('شناسه، مبلغ مثبت و دلیل عملیات را کامل کنید.'); return;
    }
    setBusy(true); setError(null);
    try {
      await moveWallet(userId.trim(), kind, value, reason.trim(), idempotencyKey());
      await load(); setAmount(''); setReason('');
      notify(kind === 'credit' ? 'مبلغ به کیف پول افزوده شد.' : 'مبلغ از کیف پول کسر شد.', 'success');
    } catch (cause) { setError(errorText(cause, 'تغییر کیف پول انجام نشد.')); }
    finally { setBusy(false); }
  }

  const columns: Column<WalletView['transactions'][number]>[] = [
    { key: 'created', header: 'زمان', sortValue: (row) => row.createdAt, render: (row) => dateText(row.createdAt) },
    { key: 'kind', header: 'نوع', render: (row) => row.kind },
    { key: 'reason', header: 'شرح', render: (row) => row.reason || '—' },
    { key: 'reference', header: 'شناسه مرجع', render: (row) => row.reference || '—' },
    { key: 'amount', header: 'مبلغ', align: 'end', sortValue: (row) => row.amount, render: (row) => formatMoney(row.amount) }
  ];

  return <section className="ds-stack" aria-label="کیف پول مشتری">
    <div className="ds-grid ds-grid--2">
      <TextField label="شناسه کاربر" value={userId} onChange={(event) => setUserId(event.target.value)} dir="ltr" placeholder="شناسهٔ کاربر از بخش کاربران" />
      <div style={{ alignSelf: 'end' }}><Button variant="primary" onClick={() => void load()} loading={loading} icon={<WalletCards size={17} aria-hidden="true" />}>نمایش کیف پول</Button></div>
    </div>
    {error && <PageError message={error} onRetry={() => void load()} />}
    {loading && <PageLoading label="در حال دریافت کیف پول…" />}
    {wallet && <>
      <Card><p className="ds-label">موجودی قابل استفاده</p><strong className="ds-stat__value">{formatMoney(wallet.balance)}</strong><Badge tone="info">{wallet.currency}</Badge></Card>
      <Card><h2 className="ds-card__title">ثبت گردش دستی</h2><p className="ds-hint">هر گردش به نام کاربر فعلی ثبت و در دفتر کیف پول نگهداری می‌شود.</p>
        <div className="ds-grid ds-grid--3">
          <TextField label="مبلغ (ریال)" inputMode="numeric" value={amount} onChange={(event) => setAmount(event.target.value)} />
          <TextField label="دلیل" value={reason} onChange={(event) => setReason(event.target.value)} />
          <div style={{ display: 'flex', alignItems: 'end', gap: 'var(--ds-space-2)', flexWrap: 'wrap' }}>
            <Button variant="primary" loading={busy} onClick={() => void move('credit')}>افزایش موجودی</Button>
            <Button variant="danger" loading={busy} onClick={() => void move('debit')}>کاهش موجودی</Button>
          </div>
        </div>
      </Card>
      <DataTable columns={columns} rows={wallet.transactions} rowKey={(row) => row.id} caption="گردش‌های کیف پول" empty={<EmptyState title="گردشی ثبت نشده است" />} />
    </>}
  </section>;
}

function GiftCardsPanel({ notify, refreshKey }: { notify: (message: string, kind?: ToastTone) => void; refreshKey: number }) {
  const [cards, setCards] = useState<GiftCardItem[]>([]);
  const [status, setStatus] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [amount, setAmount] = useState('');
  const [code, setCode] = useState('');
  const [expiresAt, setExpiresAt] = useState('');
  const [operationId, setOperationId] = useState('');

  const load = useCallback(async (signal?: AbortSignal) => {
    setLoading(true); setError(null);
    try { setCards(await listGiftCards({ status: status || undefined, skip: 0, take: 100 }, signal)); }
    catch (cause) { if (!(cause instanceof DOMException && cause.name === 'AbortError')) setError(errorText(cause, 'کارت‌های هدیه بارگذاری نشدند.')); }
    finally { if (!signal?.aborted) setLoading(false); }
  }, [status]);
  useEffect(() => { const controller = new AbortController(); void load(controller.signal); return () => controller.abort(); }, [load, refreshKey]);

  async function issue() {
    const value = Number(amount);
    if (!Number.isFinite(value) || value <= 0) { setError('مبلغ کارت باید بزرگ‌تر از صفر باشد.'); return; }
    setSaving(true); setError(null);
    try {
      await issueGiftCard({ code: code.trim() || undefined, amount: value, expiresAt: expiresAt ? new Date(expiresAt).toISOString() : null });
      setAmount(''); setCode(''); setExpiresAt(''); await load(); notify('کارت هدیه صادر شد.', 'success');
    } catch (cause) { setError(errorText(cause, 'صدور کارت هدیه انجام نشد.')); }
    finally { setSaving(false); }
  }
  async function toggle(card: GiftCardItem) {
    if (!['Active', 'Disabled'].includes(card.status)) return;
    setOperationId(card.id); setError(null);
    try { await changeGiftCardStatus(card.id, card.status.toLowerCase() === 'active' ? 'disable' : 'enable'); await load(); notify('وضعیت کارت هدیه تغییر کرد.', 'success'); }
    catch (cause) { setError(errorText(cause, 'تغییر وضعیت کارت انجام نشد.')); }
    finally { setOperationId(''); }
  }

  const columns: Column<GiftCardItem>[] = [
    { key: 'code', header: 'کد', sortValue: (row) => row.code, render: (row) => <strong dir="ltr">{row.code}</strong> },
    { key: 'balance', header: 'مانده', align: 'end', sortValue: (row) => row.balance, render: (row) => formatMoney(row.balance) },
    { key: 'initial', header: 'ارزش اولیه', align: 'end', sortValue: (row) => row.initialAmount, render: (row) => formatMoney(row.initialAmount) },
    { key: 'expires', header: 'انقضا', render: (row) => dateText(row.expiresAt) },
    { key: 'status', header: 'وضعیت', render: (row) => <Badge tone={row.status === 'Active' ? 'success' : row.status === 'Disabled' ? 'warning' : 'neutral'}>{({ Active: 'فعال', Disabled: 'غیرفعال', Exhausted: 'مصرف‌شده', Expired: 'منقضی' } as Record<string, string>)[row.status] ?? row.status}</Badge> },
    { key: 'action', header: 'عملیات', render: (row) => <Button size="sm" disabled={operationId === row.id || !['Active', 'Disabled'].includes(row.status)} loading={operationId === row.id} onClick={() => void toggle(row)}>{row.status === 'Active' ? 'غیرفعال‌سازی' : row.status === 'Disabled' ? 'فعال‌سازی' : '—'}</Button> }
  ];

  return <section className="ds-stack" aria-label="کارت هدیه">
    <Card><h2 className="ds-card__title">صدور کارت هدیه</h2><div className="ds-grid ds-grid--4">
      <TextField label="کد دلخواه (اختیاری)" dir="ltr" value={code} onChange={(event) => setCode(event.target.value.toUpperCase())} />
      <TextField label="مبلغ (ریال)" inputMode="numeric" value={amount} onChange={(event) => setAmount(event.target.value)} />
      <TextField label="تاریخ انقضا" type="datetime-local" value={expiresAt} onChange={(event) => setExpiresAt(event.target.value)} />
      <div style={{ alignSelf: 'end' }}><Button variant="primary" loading={saving} onClick={() => void issue()} icon={<Gift size={17} aria-hidden="true" />}>صدور کارت</Button></div>
    </div></Card>
    <SelectField label="فیلتر وضعیت" value={status} onChange={(event) => setStatus(event.target.value)}><option value="">همه کارت‌ها</option><option value="Active">فعال</option><option value="Disabled">غیرفعال</option></SelectField>
    {error && <PageError message={error} onRetry={() => void load()} />}
    {loading ? <PageLoading label="در حال بارگذاری کارت‌های هدیه…" /> : <DataTable columns={columns} rows={cards} rowKey={(row) => row.id} caption="کارت‌های هدیه" empty={<EmptyState title="کارت هدیه‌ای پیدا نشد" />} />}
  </section>;
}

function PointsPanel({ notify }: { notify: (message: string, kind?: ToastTone) => void }) {
  const [userId, setUserId] = useState('');
  const [points, setPoints] = useState('');
  const [reason, setReason] = useState('');
  const [view, setView] = useState<LoyaltyView | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  async function load() {
    if (!userId.trim()) { setError('شناسهٔ کاربر را وارد کنید.'); return; }
    setBusy(true); setError(null);
    try { setView(await getCustomerLoyalty(userId.trim())); }
    catch (cause) { setError(errorText(cause, 'اطلاعات امتیاز بارگذاری نشد.')); }
    finally { setBusy(false); }
  }
  async function adjust() {
    const value = Number(points);
    if (!Number.isInteger(value) || value === 0 || !reason.trim()) { setError('تعداد امتیاز صحیح و غیرصفر و دلیل را وارد کنید.'); return; }
    setBusy(true); setError(null);
    try { await adjustCustomerLoyalty(userId.trim(), value, reason.trim()); await load(); setPoints(''); setReason(''); notify('امتیاز مشتری اصلاح شد.', 'success'); }
    catch (cause) { setError(errorText(cause, 'اصلاح امتیاز انجام نشد.')); }
    finally { setBusy(false); }
  }
  const columns: Column<LoyaltyView['recent'][number]>[] = [
    { key: 'date', header: 'زمان', sortValue: (row) => row.createdAt, render: (row) => dateText(row.createdAt) },
    { key: 'kind', header: 'نوع', render: (row) => row.kind },
    { key: 'points', header: 'امتیاز', align: 'end', sortValue: (row) => row.points, render: (row) => formatNumber(row.points) },
    { key: 'reference', header: 'مرجع', render: (row) => row.reference || '—' }
  ];
  return <section className="ds-stack" aria-label="امتیاز وفاداری مشتری">
    <div className="ds-grid ds-grid--2"><TextField label="شناسه کاربر" dir="ltr" value={userId} onChange={(event) => setUserId(event.target.value)} /><div style={{ alignSelf: 'end' }}><Button onClick={() => void load()} loading={busy}>نمایش حساب امتیاز</Button></div></div>
    {error && <PageError message={error} onRetry={() => void load()} />}
    {view && <>
      <div className="ds-grid ds-grid--3"><Card><span className="ds-label">امتیاز فعلی</span><strong className="ds-stat__value">{formatNumber(view.points)}</strong></Card><Card><span className="ds-label">سطح</span><strong className="ds-stat__value">{view.tier}</strong></Card><Card><span className="ds-label">خرید در دوره</span><strong className="ds-stat__value">{formatMoney(view.windowSpend)}</strong><small className="ds-hint">سطح بعدی: {view.nextTier ?? 'بالاترین سطح'}{view.nextTier ? `، آستانه ${formatMoney(view.nextTierThreshold)}` : ''}</small></Card></div>
      <Card><h2 className="ds-card__title">اصلاح امتیاز با ثبت دلیل</h2><div className="ds-grid ds-grid--3"><TextField label="تعداد امتیاز (منفی برای کسر)" inputMode="numeric" value={points} onChange={(event) => setPoints(event.target.value)} /><TextField label="دلیل" value={reason} onChange={(event) => setReason(event.target.value)} /><div style={{ alignSelf: 'end' }}><Button variant="primary" loading={busy} onClick={() => void adjust()}>ثبت اصلاح</Button></div></div></Card>
      <DataTable columns={columns} rows={view.recent} rowKey={(row) => row.id} caption="گردش امتیاز" empty={<EmptyState title="گردش امتیازی ثبت نشده است" />} />
    </>}
  </section>;
}

function ReferralsPanel({ refreshKey }: { refreshKey: number }) {
  const [rows, setRows] = useState<ReferralItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [retry, setRetry] = useState(0);
  useEffect(() => { const controller = new AbortController(); setLoading(true); setError(null); listReferrals({ skip: 0, take: 200 }, controller.signal).then(setRows).catch((cause) => { if (!(cause instanceof DOMException && cause.name === 'AbortError')) setError(errorText(cause, 'گزارش معرفی دوستان بارگذاری نشد.')); }).finally(() => { if (!controller.signal.aborted) setLoading(false); }); return () => controller.abort(); }, [refreshKey, retry]);
  const columns: Column<ReferralItem>[] = [
    { key: 'code', header: 'کد معرف', sortValue: (row) => row.code, render: (row) => <strong dir="ltr">{row.code}</strong> },
    { key: 'inviter', header: 'معرف', render: (row) => <code dir="ltr">{row.inviterUserId}</code> },
    { key: 'invitee', header: 'دعوت‌شده', render: (row) => <code dir="ltr">{row.inviteeUserId}</code> },
    { key: 'status', header: 'وضعیت', render: (row) => row.status },
    { key: 'reward', header: 'امتیاز پاداش', align: 'end', render: (row) => `${formatNumber(row.inviterPoints)} / ${formatNumber(row.inviteePoints)}` },
    { key: 'created', header: 'ثبت', sortValue: (row) => row.createdAt, render: (row) => dateText(row.createdAt) }
  ];
  if (error) return <PageError message={error} onRetry={() => setRetry((value) => value + 1)} />;
  return loading ? <PageLoading label="در حال بارگذاری معرفی‌ها…" /> : <DataTable columns={columns} rows={rows} rowKey={(row) => row.id} caption="گزارش معرفی دوستان" empty={<EmptyState title="معرفی‌ای ثبت نشده است" />} />;
}

function AbandonedPanel({ notify, refreshKey }: { notify: (message: string, kind?: ToastTone) => void; refreshKey: number }) {
  const [rows, setRows] = useState<AbandonedCartItem[]>([]);
  const [report, setReport] = useState<AbandonedCartReport | null>(null);
  const [status, setStatus] = useState('Open');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [busyId, setBusyId] = useState('');
  const [retry, setRetry] = useState(0);
  const load = useCallback(async (signal?: AbortSignal) => {
    setLoading(true); setError(null);
    try { const [list, summary] = await Promise.all([listAbandonedCarts({ status: status || undefined, skip: 0, take: 200 }, signal), getAbandonedCartReport(signal)]); setRows(list); setReport(summary); }
    catch (cause) { if (!(cause instanceof DOMException && cause.name === 'AbortError')) setError(errorText(cause, 'گزارش سبدهای رهاشده بارگذاری نشد.')); }
    finally { if (!signal?.aborted) setLoading(false); }
  }, [status]);
  useEffect(() => { const controller = new AbortController(); void load(controller.signal); return () => controller.abort(); }, [load, refreshKey, retry]);
  async function remind(row: AbandonedCartItem) {
    setBusyId(row.id); setError(null);
    try { await remindAbandonedCart(row.id); await load(); notify('یادآوری در صف ارسال قرار گرفت.', 'success'); }
    catch (cause) { setError(errorText(cause, 'یادآوری برای این سبد انجام نشد.')); }
    finally { setBusyId(''); }
  }
  const columns: Column<AbandonedCartItem>[] = [
    { key: 'cart', header: 'سبد', render: (row) => <code dir="ltr">{row.cartId}</code> },
    { key: 'user', header: 'کاربر', render: (row) => row.userId ? <code dir="ltr">{row.userId}</code> : 'مهمان' },
    { key: 'value', header: 'ارزش', align: 'end', sortValue: (row) => row.value, render: (row) => formatMoney(row.value) },
    { key: 'lines', header: 'ردیف', align: 'end', render: (row) => formatNumber(row.lineCount) },
    { key: 'activity', header: 'آخرین فعالیت', sortValue: (row) => row.lastActivityAt, render: (row) => dateText(row.lastActivityAt) },
    { key: 'reminders', header: 'یادآوری', align: 'end', render: (row) => formatNumber(row.reminderCount) },
    { key: 'action', header: 'عملیات', render: (row) => <Button size="sm" loading={busyId === row.id} disabled={!row.userId || row.status !== 'Open' || Boolean(busyId)} onClick={() => void remind(row)} icon={<Send size={15} aria-hidden="true" />}>یادآوری</Button> }
  ];
  return <section className="ds-stack" aria-label="سبدهای رهاشده">
    {report && <div className="ds-grid ds-grid--4"><Card><span className="ds-label">سبد باز</span><strong className="ds-stat__value">{formatNumber(report.open)}</strong><small>{formatMoney(report.openValue)}</small></Card><Card><span className="ds-label">یادآوری‌شده</span><strong className="ds-stat__value">{formatNumber(report.reminded)}</strong></Card><Card><span className="ds-label">تبدیل‌شده</span><strong className="ds-stat__value">{formatNumber(report.converted)}</strong><small>{formatMoney(report.convertedValue)}</small></Card><Card><span className="ds-label">نرخ تبدیل</span><strong className="ds-stat__value">{formatNumber(report.conversionRate)}٪</strong></Card></div>}
    <SelectField label="وضعیت سبد" value={status} onChange={(event) => setStatus(event.target.value)}><option value="">همه</option><option value="Open">باز</option><option value="Reminded">یادآوری‌شده</option><option value="Converted">تبدیل‌شده</option><option value="Closed">بسته</option></SelectField>
    {error && <PageError message={error} onRetry={() => setRetry((value) => value + 1)} />}
    {loading ? <PageLoading label="در حال دریافت سبدها…" /> : <DataTable columns={columns} rows={rows} rowKey={(row) => row.id} caption="سبدهای رهاشده" empty={<EmptyState title="سبدی در این وضعیت پیدا نشد" />} />}
  </section>;
}
