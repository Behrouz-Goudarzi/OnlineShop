import type { ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import { useAuth } from './AuthProvider';
import { hasRole, type Role } from './permissions';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Seo } from '../components/ui/Seo';

/** Blocks a route until the session is restored, then sends visitors to the login page. */
export function RequireAuth({ children }: { children: ReactNode }) {
  const { status } = useAuth();
  const location = useLocation();
  if (status === 'loading') return <><Seo title="حساب من | فروشگاه" noIndex /><PageSkeleton /></>;
  if (status !== 'authenticated') return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />;
  return <>{children}</>;
}

/** Blocks a route for a signed-in user who lacks the role. */
export function RequireRole({ role, children }: { role: Role | string; children: ReactNode }) {
  const { status, user } = useAuth();
  if (status === 'loading') return <PageSkeleton />;
  if (!hasRole(user, role)) {
    return (
      <section className="state-panel" role="alert">
        <h1>دسترسی مجاز نیست</h1>
        <p>این بخش برای حساب شما در دسترس نیست.</p>
      </section>
    );
  }
  return <>{children}</>;
}
