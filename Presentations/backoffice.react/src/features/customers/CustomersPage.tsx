import { useEffect, useMemo, useState } from 'react';
import { Info, RefreshCw, Search, Users } from 'lucide-react';
import { listUsers } from '../../api/resources/users/actions/listUsers';
import type { AdminUser } from '../../api/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { formatNumber } from '../../lib/format';
import styles from './CustomersPage.module.css';

export function CustomersPage() {
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [search, setSearch] = useState('');

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    listUsers(controller.signal)
      .then((result) => setUsers(result))
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری کاربران انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const visible = useMemo(() => {
    const term = search.trim().toLowerCase();
    if (!term) return users;
    return users.filter((user) =>
      user.displayName.toLowerCase().includes(term) || user.email.toLowerCase().includes(term));
  }, [search, users]);

  const activeCount = users.filter((user) => user.isActive).length;

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>کاربران</h1>
          <p>{formatNumber(users.length)} کاربر در سامانه ثبت شده است.</p>
        </div>
        <button type="button" className="button button-secondary" onClick={() => setRefreshKey((key) => key + 1)}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </header>

      <section className={styles.notice} aria-label="محدودیت دادهٔ کاربران">
        <Info aria-hidden="true" />
        <div>
          <strong>این صفحه فقط داده‌های <span dir="ltr">GET /api/users</span> را نشان می‌دهد.</strong>
          <p>
            تعداد سفارش، مبلغ خرید، بخش‌بندی مشتری و نقش هر کاربر از این API در دسترس نیست و در این صفحه
            نمایش داده نمی‌شود. ویرایش نقش یا ساخت کاربر هم endpoint ندارد و فعلاً ممکن نیست.
          </p>
        </div>
      </section>

      {!loading && !error && users.length > 0 && (
        <div className={styles.metrics}>
          <div className={styles.metric}>
            <span>کل کاربران</span>
            <strong>{formatNumber(users.length)}</strong>
          </div>
          <div className={styles.metric}>
            <span>فعال</span>
            <strong>{formatNumber(activeCount)}</strong>
          </div>
          <div className={styles.metric}>
            <span>غیرفعال</span>
            <strong>{formatNumber(users.length - activeCount)}</strong>
          </div>
        </div>
      )}

      <label className={styles.search}>
        <Search aria-hidden="true" />
        <span className="visually-hidden">جست‌وجوی کاربر</span>
        <input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="نام یا ایمیل کاربر" />
      </label>

      {loading ? (
        <PageLoading label="در حال بارگذاری کاربران…" />
      ) : error ? (
        <PageError message={error} onRetry={() => setRefreshKey((key) => key + 1)} />
      ) : users.length === 0 ? (
        <EmptyState title="کاربری ثبت نشده است">
          پس از ثبت نخستین حساب، فهرست کاربران در این صفحه نمایش داده می‌شود.
        </EmptyState>
      ) : visible.length === 0 ? (
        <EmptyState title="کاربری با این جست‌وجو پیدا نشد">عبارت جست‌وجو را تغییر دهید.</EmptyState>
      ) : (
        <div className={styles.tableWrap}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>کاربر</th>
                <th>ایمیل</th>
                <th>وضعیت</th>
              </tr>
            </thead>
            <tbody>
              {visible.map((user) => (
                <tr key={user.id}>
                  <td data-label="کاربر">
                    <div className={styles.userCell}>
                      <Users aria-hidden="true" />
                      <strong>{user.displayName || 'بدون نام نمایشی'}</strong>
                    </div>
                  </td>
                  <td data-label="ایمیل"><span dir="ltr">{user.email}</span></td>
                  <td data-label="وضعیت">
                    <span className={`${styles.badge} ${user.isActive ? styles.active : styles.inactive}`}>
                      {user.isActive ? 'فعال' : 'غیرفعال'}
                    </span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
