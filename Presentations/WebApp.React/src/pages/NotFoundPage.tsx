import { Link } from 'react-router-dom';
import { Seo } from '../components/ui/Seo';

export function NotFoundPage() {
  return (
    <>
      <Seo title="صفحه پیدا نشد | فروشگاه" noIndex />
      <section className="state-panel">
        <p className="eyebrow">۴۰۴</p>
        <h1>این صفحه پیدا نشد</h1>
        <p>ممکن است نشانی تغییر کرده باشد یا محصول حذف شده باشد.</p>
        <div className="hero-actions">
          <Link className="button button-primary" to="/">بازگشت به خانه</Link>
          <Link className="button button-secondary" to="/search">جست‌وجو در فروشگاه</Link>
        </div>
      </section>
    </>
  );
}
