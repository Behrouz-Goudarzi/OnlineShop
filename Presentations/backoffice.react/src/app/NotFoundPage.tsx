import { Link } from 'react-router-dom';
import { EmptyState } from '../components/ui/PageState';

export function NotFoundPage() {
  return (
    <main className="app-centered">
      <div className="panel">
        <EmptyState title="صفحه پیدا نشد">
          نشانی واردشده در پنل مدیریت وجود ندارد.
        </EmptyState>
        <p style={{ textAlign: 'center', marginBlockEnd: 0 }}>
          <Link to="/">بازگشت به نمای کلی</Link>
        </p>
      </div>
    </main>
  );
}
