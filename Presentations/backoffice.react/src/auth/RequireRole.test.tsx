import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import type { CurrentUser } from '../api/types';
import { listAccounts } from '../api/resources/accounting/actions/listAccounts';
import { ToastProvider } from '../components/ui/ToastProvider';
import { AccountingPage } from '../features/accounting/AccountingPage';

vi.mock('../api/resources/accounting/actions/listAccounts', () => ({ listAccounts: vi.fn() }));

const auth = vi.hoisted(() => ({
  value: {
    status: 'authenticated' as 'loading' | 'anonymous' | 'authenticated',
    user: null as CurrentUser | null
  }
}));

vi.mock('./AuthProvider', () => ({
  useAuth: () => auth.value
}));

import { RequireRole } from './RequireRole';

function renderGuard(role: string) {
  return render(
    <MemoryRouter initialEntries={['/private']}>
      <Routes>
        <Route path="/private" element={<RequireRole roles={[role]}><p>محتوای محافظت‌شده</p></RequireRole>} />
        <Route path="/login" element={<p>صفحهٔ ورود</p>} />
      </Routes>
    </MemoryRouter>
  );
}

describe('RequireRole', () => {
  it('renders the protected content for an allowed role', () => {
    auth.value = {
      status: 'authenticated',
      user: { id: '1', email: 'a@example.com', name: 'A', displayName: 'A', roles: ['BackOffice'] }
    };
    renderGuard('BackOffice');
    expect(screen.getByText('محتوای محافظت‌شده')).toBeInTheDocument();
  });

  it('shows a denial for a warehouse user on a BackOffice route', () => {
    auth.value = {
      status: 'authenticated',
      user: { id: '1', email: 'w@example.com', name: 'W', displayName: 'W', roles: ['Warehouse'] }
    };
    renderGuard('BackOffice');
    expect(screen.getByRole('alert')).toHaveTextContent('دسترسی مجاز نیست');
    expect(screen.queryByText('محتوای محافظت‌شده')).not.toBeInTheDocument();
  });

  it('sends an anonymous visitor to login', () => {
    auth.value = { status: 'anonymous', user: null };
    renderGuard('BackOffice');
    expect(screen.getByText('صفحهٔ ورود')).toBeInTheDocument();
  });

  it('removes loaded accounting data immediately when the authenticated role loses access', async () => {
    vi.mocked(listAccounts).mockResolvedValue([
      { id: 'account-private', code: '9911', name: 'PRIVATE_ROLE_MARKER', type: 'Asset' }
    ]);
    auth.value = {
      status: 'authenticated',
      user: { id: '1', email: 'a@example.com', name: 'A', displayName: 'A', roles: ['BackOffice'] }
    };
    const accountingRoute = () => (
      <MemoryRouter initialEntries={['/private']}>
        <Routes>
          <Route path="/private" element={
            <RequireRole roles={['BackOffice']}>
              <ToastProvider><AccountingPage /></ToastProvider>
            </RequireRole>
          } />
        </Routes>
      </MemoryRouter>
    );
    const { rerender } = render(accountingRoute());

    expect(await screen.findByText('PRIVATE_ROLE_MARKER')).toBeInTheDocument();

    auth.value = {
      status: 'authenticated',
      user: { id: '1', email: 'a@example.com', name: 'A', displayName: 'A', roles: ['Warehouse'] }
    };
    rerender(accountingRoute());

    expect(screen.getByRole('alert')).toHaveTextContent('دسترسی مجاز نیست');
    expect(screen.queryByText('PRIVATE_ROLE_MARKER')).not.toBeInTheDocument();
  });
});
