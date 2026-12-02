import { Navigate } from 'react-router-dom';
import { Eye, ShieldCheck } from 'lucide-react';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card } from '../../components/ds';
import { PageLoading } from '../../components/ui/PageState';

export function ImpersonationPage() {
  const { user, status, impersonating, endImpersonation } = useAuth();
  if (status === 'loading') return <PageLoading label="در حال بررسی نشست…" />;
  if (!impersonating || !user) return <Navigate to="/customers" replace />;

  return <div className="page">
    <header className="page-header">
      <div><h1>مشاهدهٔ فقط‌خواندنی حساب مشتری</h1><p>این نشست کوتاه‌مدت است و هر درخواست تغییردهنده در API مسدود می‌شود.</p></div>
    </header>
    <Card>
      <div className="ds-callout"><ShieldCheck aria-hidden="true" /><div><strong>حالت مشاهدهٔ نمایشی فعال است</strong><p>فعالیت شما به‌عنوان مدیر ثبت می‌شود. توکن این نشست ۱۵ دقیقه اعتبار دارد و قابل تمدید نیست.</p></div></div>
      <dl className="ds-kv" style={{ marginTop: 'var(--ds-space-4)' }}>
        <div><dt>نام حساب</dt><dd>{user.displayName || user.name || '—'}</dd></div>
        <div><dt>ایمیل</dt><dd dir="ltr">{user.email}</dd></div>
        <div><dt>شناسه</dt><dd><code dir="ltr">{user.id}</code></dd></div>
        <div><dt>نقش‌های حساب</dt><dd>{user.roles.join('، ') || '—'}</dd></div>
      </dl>
      <p className="ds-hint">برای مشاهدهٔ اطلاعات شخصی و نشانی‌ها از ابزار «مشتریان» استفاده کنید؛ اطلاعات حساس آنجا با ثبت حسابرسی آشکار می‌شود.</p>
      <Button variant="primary" onClick={() => void endImpersonation()} icon={<Eye size={17} aria-hidden="true" />}>بازگشت به حساب مدیر</Button>
    </Card>
  </div>;
}
