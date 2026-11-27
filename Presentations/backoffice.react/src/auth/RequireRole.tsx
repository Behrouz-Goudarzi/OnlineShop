import type { ReactNode } from 'react';
import { Navigate } from 'react-router-dom';
import { useAuth } from './AuthProvider';
import { hasAnyRole } from './permissions';
import { ForbiddenPage, PageLoading } from '../components/ui/PageState';

/** Role-aware route guard. The API policy remains the actual authorization boundary. */
export function RequireRole({ roles, children, message }: {
  roles: readonly string[];
  children: ReactNode;
  message?: string;
}) {
  const { status, user } = useAuth();

  if (status === 'loading') return <PageLoading label="در حال بررسی دسترسی…" />;
  if (status !== 'authenticated' || !user) return <Navigate to="/login" replace />;
  if (!hasAnyRole(user, roles)) return <ForbiddenPage message={message} />;
  return <>{children}</>;
}
