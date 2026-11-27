import { useCallback, useEffect, useState } from 'react';
import { RefreshCw, ShieldCheck } from 'lucide-react';
import { listAuditEntries } from '../../api/resources/audit/actions/listAuditEntries';
import type { AuditEntryItem } from '../../api/resources/audit/types';
import { Badge, Button, Card, DataTable, SelectField, TextField, type Column } from '../../components/ds';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';

const pageSize = 50;

const entityOptions = [
  { value: '', label: 'همه' },
  { value: 'catalog', label: 'کاتالوگ' },
  { value: 'inventory', label: 'انبار' },
  { value: 'orders', label: 'سفارش‌ها' },
  { value: 'payments', label: 'پرداخت‌ها' },
  { value: 'accounting', label: 'حسابداری' },
  { value: 'content', label: 'محتوا' },
  { value: 'shipping', label: 'ارسال' },
  { value: 'site-settings', label: 'تنظیمات' },
  { value: 'uploads', label: 'آپلودها' }
];

function formatDate(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return new Intl.DateTimeFormat('fa-IR', {
    dateStyle: 'short',
    timeStyle: 'medium',
    timeZone: 'Asia/Tehran'
  }).format(date);
}

/**
 * Reads the audit trail written by the API for every successful back-office mutation.
 * It is an access trail: who changed what, when and from where.
 */
export function AuditPage() {
  const [entries, setEntries] = useState<AuditEntryItem[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [entityType, setEntityType] = useState('');
  const [actorId, setActorId] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listAuditEntries(
      {
        page,
        pageSize,
        entityType: entityType || undefined,
        actorId: actorId.trim() || undefined
      },
      controller.signal
    )
      .then((result) => {
        setEntries(result.items);
        setTotalCount(result.totalCount);
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری ردپای حسابرسی انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [page, entityType, actorId, refreshKey]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  const columns: Column<AuditEntryItem>[] = [
    {
      key: 'occurredAt',
      header: 'زمان',
      sortValue: (row) => row.occurredAt,
      render: (row) => <span style={{ whiteSpace: 'nowrap' }}>{formatDate(row.occurredAt)}</span>
    },
    {
      key: 'actor',
      header: 'کاربر',
      sortValue: (row) => row.actorName ?? row.actorId ?? '',
      render: (row) => row.actorName || row.actorId || '—'
    },
    {
      key: 'entityType',
      header: 'بخش',
      sortValue: (row) => row.entityType,
      render: (row) => <Badge tone="info">{row.entityType}</Badge>
    },
    {
      key: 'action',
      header: 'عملیات',
      sortValue: (row) => row.action,
      render: (row) => <code style={{ fontSize: 'var(--ds-text-xs)' }}>{row.action}</code>
    },
    {
      key: 'statusCode',
      header: 'کد',
      align: 'end',
      sortValue: (row) => row.statusCode,
      render: (row) => (
        <Badge tone={row.statusCode < 300 ? 'success' : row.statusCode < 400 ? 'warning' : 'danger'}>
          {row.statusCode}
        </Badge>
      )
    },
    {
      key: 'ipAddress',
      header: 'IP',
      render: (row) => <span dir="ltr">{row.ipAddress ?? '—'}</span>
    }
  ];

  return (
    <div style={{ display: 'grid', gap: 'var(--ds-space-5)' }}>
      <Card
        title="ردپای حسابرسی"
        actions={
          <Button icon={<RefreshCw size={18} aria-hidden="true" />} onClick={refresh} loading={loading}>
            تازه‌سازی
          </Button>
        }
      >
        <p className="ds-hint" style={{ marginTop: 0 }}>
          هر تغییر موفق در پنل مدیریت ثبت می‌شود: کاربر، زمان، مسیر و کد پاسخ. این رکوردها فقط افزودنی‌اند.
        </p>
        <div style={{ display: 'grid', gap: 'var(--ds-space-4)', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))' }}>
          <SelectField label="بخش" value={entityType} onChange={(event) => { setPage(1); setEntityType(event.target.value); }}>
            {entityOptions.map((option) => (
              <option key={option.value} value={option.value}>{option.label}</option>
            ))}
          </SelectField>
          <TextField
            label="شناسهٔ کاربر"
            placeholder="اختیاری"
            value={actorId}
            onChange={(event) => { setPage(1); setActorId(event.target.value); }}
            hint="شناسهٔ کاربری که عملیات را انجام داده است."
          />
        </div>
      </Card>

      {error ? (
        <PageError message={error} onRetry={refresh} />
      ) : loading && !entries.length ? (
        <PageLoading label="در حال خواندن ردپای حسابرسی…" />
      ) : !entries.length ? (
        <EmptyState title="هنوز رکوردی ثبت نشده">
          <ShieldCheck size={18} aria-hidden="true" /> با اولین تغییر در پنل، رکورد اینجا ظاهر می‌شود.
        </EmptyState>
      ) : (
        <>
          <DataTable caption="ردپای حسابرسی" columns={columns} rows={entries} rowKey={(row) => row.id} loading={loading} />
          <div className="ds-pagination" role="navigation" aria-label="صفحه‌بندی ردپای حسابرسی">
            <Button size="sm" onClick={() => setPage((current) => Math.max(1, current - 1))} disabled={page <= 1}>
              قبلی
            </Button>
            <span className="ds-hint">
              صفحهٔ {page.toLocaleString('fa-IR')} از {totalPages.toLocaleString('fa-IR')} — {totalCount.toLocaleString('fa-IR')} رکورد
            </span>
            <Button size="sm" onClick={() => setPage((current) => Math.min(totalPages, current + 1))} disabled={page >= totalPages}>
              بعدی
            </Button>
          </div>
        </>
      )}
    </div>
  );
}
