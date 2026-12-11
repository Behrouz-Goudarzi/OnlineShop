import { useCallback, useEffect, useState } from 'react';
import { Copy, Plus, RefreshCw, Ticket } from 'lucide-react';
import { changeCouponStatus } from '../../api/resources/promotions/actions/changeCouponStatus';
import { createCoupon } from '../../api/resources/promotions/actions/createCoupon';
import { getCouponPerformance } from '../../api/resources/promotions/actions/getCouponPerformance';
import { listCoupons } from '../../api/resources/promotions/actions/listCoupons';
import { updateCoupon } from '../../api/resources/promotions/actions/updateCoupon';
import type { CouponInput, CouponItem, CouponPerformance } from '../../api/resources/promotions/types';
import { Badge, Button, Card, DataTable, Modal, SelectField, Switch, TextField, type Column } from '../../components/ds';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { formatMoney } from '../../lib/format';

const pageSize = 20;

const statusLabels: Record<string, string> = {
  Draft: 'پیش‌نویس',
  Active: 'فعال',
  Disabled: 'غیرفعال',
  Archived: 'بایگانی'
};

const statusTones: Record<string, 'neutral' | 'success' | 'warning' | 'danger'> = {
  Draft: 'neutral',
  Active: 'success',
  Disabled: 'warning',
  Archived: 'danger'
};

function toLocalInput(value: string | null | undefined): string {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  const pad = (part: number) => String(part).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

function fromLocalInput(value: string): string {
  // The input is local time; the API stores UTC (D-13).
  return value ? new Date(value).toISOString() : '';
}

const emptyForm: CouponInput = {
  code: '',
  kind: 'Percentage',
  value: 10,
  minimumSubtotal: 0,
  startsAt: new Date().toISOString(),
  endsAt: null,
  globalLimit: 0,
  perUserLimit: 1,
  isExclusive: false
};

/**
 * Coupon management. The list shows the real usage counter; the editor writes through an ETag so
 * two admins cannot overwrite each other (D-14), and the performance panel reads the redemption
 * rows the payment callback writes (D-10).
 */
export function CouponsPage() {
  const { notify } = useToast();
  const [items, setItems] = useState<CouponItem[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  const [editing, setEditing] = useState<CouponItem | null>(null);
  const [creating, setCreating] = useState(false);
  const [form, setForm] = useState<CouponInput>(emptyForm);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [performance, setPerformance] = useState<CouponPerformance | null>(null);

  const reload = useCallback(() => setRefreshKey((key) => key + 1), []);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listCoupons({ page, pageSize, search: search.trim() || undefined, status: status || undefined }, controller.signal)
      .then((result) => {
        setItems(result.items);
        setTotalCount(result.totalCount);
      })
      .catch((cause: unknown) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری کدهای تخفیف انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [page, search, status, refreshKey]);

  function openCreate() {
    setForm(emptyForm);
    setFormError(null);
    setCreating(true);
  }

  function openEdit(coupon: CouponItem) {
    setForm({
      code: coupon.code,
      kind: coupon.kind === 'FixedAmount' ? 'FixedAmount' : 'Percentage',
      value: coupon.value,
      minimumSubtotal: coupon.minimumSubtotal,
      startsAt: coupon.startsAt,
      endsAt: coupon.endsAt ?? null,
      globalLimit: coupon.globalLimit,
      perUserLimit: coupon.perUserLimit,
      isExclusive: coupon.isExclusive
    });
    setFormError(null);
    setEditing(coupon);
  }

  async function save() {
    setSaving(true);
    setFormError(null);
    try {
      if (editing) {
        await updateCoupon(
          editing.id,
          {
            kind: form.kind,
            value: form.value,
            minimumSubtotal: form.minimumSubtotal,
            startsAt: form.startsAt,
            endsAt: form.endsAt ?? null,
            globalLimit: form.globalLimit,
            perUserLimit: form.perUserLimit,
            isExclusive: form.isExclusive
          },
          editing.etag
        );
        notify('کد تخفیف ذخیره شد.', 'success');
      } else {
        await createCoupon(form);
        notify('کد تخفیف ساخته شد و در وضعیت پیش‌نویس است.', 'success');
      }
      setEditing(null);
      setCreating(false);
      reload();
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'ذخیره انجام نشد.');
    } finally {
      setSaving(false);
    }
  }

  async function setCouponStatus(coupon: CouponItem, next: 'Active' | 'Disabled' | 'Archived') {
    try {
      await changeCouponStatus(coupon.id, next);
      notify(`وضعیت «${coupon.code}» به ${statusLabels[next]} تغییر کرد.`, 'success');
      reload();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'تغییر وضعیت انجام نشد.', 'error');
    }
  }

  async function copyCouponCode(code: string) {
    try {
      await navigator.clipboard.writeText(code);
      notify(`کد «${code}» کپی شد.`, 'success');
    } catch {
      notify('کپی کد انجام نشد.', 'error');
    }
  }

  async function openPerformance(coupon: CouponItem) {
    try {
      setPerformance(await getCouponPerformance(coupon.id));
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'گزارش این کد بارگذاری نشد.', 'error');
    }
  }

  const columns: Column<CouponItem>[] = [
    {
      key: 'code',
      header: 'کد',
      sortValue: (row) => row.code,
      render: (row) => <strong dir="ltr">{row.code}</strong>
    },
    {
      key: 'value',
      header: 'مقدار',
      sortValue: (row) => row.value,
      render: (row) => (row.kind === 'Percentage' ? `${row.value}٪` : formatMoney(row.value))
    },
    {
      key: 'minimum',
      header: 'حداقل سبد',
      sortValue: (row) => row.minimumSubtotal,
      render: (row) => (row.minimumSubtotal > 0 ? formatMoney(row.minimumSubtotal) : '—')
    },
    {
      key: 'usage',
      header: 'استفاده',
      sortValue: (row) => row.usedCount,
      render: (row) => `${row.usedCount}${row.globalLimit > 0 ? ` از ${row.globalLimit}` : ''}`
    },
    {
      key: 'status',
      header: 'وضعیت',
      sortValue: (row) => row.status,
      render: (row) => <Badge tone={statusTones[row.status] ?? 'neutral'}>{statusLabels[row.status] ?? row.status}</Badge>
    },
    {
      key: 'actions',
      header: 'دستورها',
      render: (row) => (
        <div className="ds-row-actions">
          <Button size="sm" variant="ghost" onClick={() => copyCouponCode(row.code)}>
            <Copy size={14} aria-hidden="true" /> کپی کد
          </Button>
          <Button size="sm" variant="ghost" onClick={() => openEdit(row)}>ویرایش</Button>
          <Button size="sm" variant="ghost" onClick={() => openPerformance(row)}>گزارش</Button>
          {row.status !== 'Active' && row.status !== 'Archived' ? (
            <Button size="sm" variant="secondary" onClick={() => setCouponStatus(row, 'Active')}>فعال‌سازی</Button>
          ) : null}
          {row.status === 'Active' ? (
            <Button size="sm" variant="secondary" onClick={() => setCouponStatus(row, 'Disabled')}>غیرفعال</Button>
          ) : null}
        </div>
      )
    }
  ];

  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  return (
    <div className="ds-stack">
      <header className="ds-page-heading">
        <div>
          <h1>کدهای تخفیف</h1>
          <p className="muted">
            هر کد در لحظهٔ ثبت سفارش دوباره بررسی می‌شود و استفاده فقط پس از پرداخت موفق شمرده می‌شود.
          </p>
        </div>
        <div className="ds-row-actions">
          <Button variant="secondary" onClick={reload} aria-label="تازه‌سازی فهرست">
            <RefreshCw size={16} aria-hidden="true" /> تازه‌سازی
          </Button>
          <Button onClick={openCreate}>
            <Plus size={16} aria-hidden="true" /> کد تازه
          </Button>
        </div>
      </header>

      <Card variant="glass">
        <div className="ds-filters">
          <TextField
            label="جست‌وجوی کد"
            value={search}
            onChange={(event) => { setSearch(event.target.value); setPage(1); }}
            placeholder="مثلاً NOWRUZ"
          />
          <SelectField
            label="وضعیت"
            value={status}
            onChange={(event) => { setStatus(event.target.value); setPage(1); }}
          >
            <option value="">همه</option>
            <option value="Draft">پیش‌نویس</option>
            <option value="Active">فعال</option>
            <option value="Disabled">غیرفعال</option>
            <option value="Archived">بایگانی</option>
          </SelectField>
        </div>
      </Card>

      {loading && items.length === 0 ? <PageLoading label="در حال بارگذاری کدهای تخفیف…" /> : null}
      {error ? <PageError message={error} onRetry={reload} /> : null}
      {!loading && !error && items.length === 0 ? (
        <EmptyState title="کد تخفیفی ثبت نشده است">
          <Ticket size={18} aria-hidden="true" /> با دکمهٔ «کد تازه» نخستین کد را بسازید؛ تا فعال نشود در فروشگاه پذیرفته نمی‌شود.
        </EmptyState>
      ) : null}

      {items.length > 0 ? (
        <Card variant="glass">
          <DataTable
            caption="فهرست کدهای تخفیف"
            columns={columns}
            rows={items}
            rowKey={(row) => row.id}
            initialSort={{ key: 'code', direction: 'asc' }}
          />
          <div className="ds-pagination">
            <Button size="sm" variant="ghost" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>
              قبلی
            </Button>
            <span>صفحهٔ {page} از {totalPages}</span>
            <Button size="sm" variant="ghost" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}>
              بعدی
            </Button>
          </div>
        </Card>
      ) : null}

      <Modal
        open={creating || editing !== null}
        title={editing ? `ویرایش کد ${editing.code}` : 'کد تخفیف تازه'}
        onClose={() => { setCreating(false); setEditing(null); }}
      >
        <div className="ds-form-grid">
          <TextField
            label="کد"
            value={form.code}
            disabled={Boolean(editing)}
            onChange={(event) => setForm({ ...form, code: event.target.value.toUpperCase() })}
            hint="حروف انگلیسی، رقم، خط تیره و زیرخط؛ بین ۳ تا ۳۲ نویسه."
            dir="ltr"
            required
          />
          <SelectField
            label="نوع"
            value={form.kind}
            onChange={(event) => setForm({ ...form, kind: event.target.value as CouponInput['kind'] })}
          >
            <option value="Percentage">درصدی</option>
            <option value="FixedAmount">مبلغ ثابت (ریال)</option>
          </SelectField>
          <TextField
            label={form.kind === 'Percentage' ? 'درصد تخفیف' : 'مبلغ تخفیف (ریال)'}
            type="number"
            min={1}
            value={form.value}
            onChange={(event) => setForm({ ...form, value: Number(event.target.value) })}
            required
          />
          <TextField
            label="حداقل مبلغ سبد (ریال)"
            type="number"
            min={0}
            value={form.minimumSubtotal}
            onChange={(event) => setForm({ ...form, minimumSubtotal: Number(event.target.value) })}
            hint="صفر یعنی بدون حداقل."
          />
          <TextField
            label="شروع اعتبار"
            type="datetime-local"
            value={toLocalInput(form.startsAt)}
            onChange={(event) => setForm({ ...form, startsAt: fromLocalInput(event.target.value) })}
            required
          />
          <TextField
            label="پایان اعتبار"
            type="datetime-local"
            value={toLocalInput(form.endsAt)}
            onChange={(event) => setForm({ ...form, endsAt: event.target.value ? fromLocalInput(event.target.value) : null })}
            hint="خالی یعنی بدون انقضا."
          />
          <TextField
            label="سقف کل استفاده"
            type="number"
            min={0}
            value={form.globalLimit}
            onChange={(event) => setForm({ ...form, globalLimit: Number(event.target.value) })}
            hint="صفر یعنی نامحدود."
          />
          <TextField
            label="سقف استفادهٔ هر کاربر"
            type="number"
            min={0}
            value={form.perUserLimit}
            onChange={(event) => setForm({ ...form, perUserLimit: Number(event.target.value) })}
            hint="صفر یعنی نامحدود."
          />
          <Switch
            label="انحصاری (با تخفیف‌های دیگر جمع نمی‌شود)"
            checked={form.isExclusive}
            onChange={(checked) => setForm({ ...form, isExclusive: checked })}
          />
        </div>
        {formError ? <p className="ds-error" role="alert">{formError}</p> : null}
        <div className="ds-row-actions">
          <Button onClick={save} loading={saving} disabled={saving}>
            {editing ? 'ذخیرهٔ تغییرات' : 'ساخت کد'}
          </Button>
          <Button variant="ghost" onClick={() => { setCreating(false); setEditing(null); }}>انصراف</Button>
        </div>
      </Modal>

      <Modal open={performance !== null} title={performance ? `گزارش کد ${performance.code}` : 'گزارش'} onClose={() => setPerformance(null)}>
        {performance ? (
          <dl className="ds-kv">
            <div><dt>رزروشده</dt><dd>{performance.reserved}</dd></div>
            <div><dt>استفاده‌شده</dt><dd>{performance.consumed}</dd></div>
            <div><dt>آزادشده</dt><dd>{performance.released}</dd></div>
            <div><dt>مجموع تخفیف داده‌شده</dt><dd>{formatMoney(performance.discountGiven)}</dd></div>
            <div><dt>سقف کل</dt><dd>{performance.globalLimit > 0 ? performance.globalLimit : 'نامحدود'}</dd></div>
            <div><dt>سقف هر کاربر</dt><dd>{performance.perUserLimit > 0 ? performance.perUserLimit : 'نامحدود'}</dd></div>
          </dl>
        ) : null}
      </Modal>
    </div>
  );
}
