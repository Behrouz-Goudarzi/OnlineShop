import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { Link, MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { AuthProvider } from '../auth/AuthProvider';
import { getMe } from '../api/resources/auth/actions/getMe';
import { login } from '../api/resources/auth/actions/login';
import { LoginPage } from './LoginPage';

vi.mock('../api/resources/auth/actions/getMe', () => ({ getMe: vi.fn() }));
vi.mock('../api/resources/auth/actions/login', () => ({ login: vi.fn() }));
vi.mock('../auth/tokenStorage', () => ({ readSession: () => null, writeSession: vi.fn() }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));

const getMeMock = vi.mocked(getMe);
const loginMock = vi.mocked(login);

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason?: unknown) => void;
  const promise = new Promise<T>((resolvePromise, rejectPromise) => {
    resolve = resolvePromise;
    reject = rejectPromise;
  });
  return { promise, resolve, reject };
}

function CheckoutStart() {
  return <Link to="/login?returnTo=/checkout">ورود از تسویه‌حساب</Link>;
}

function CurrentRoute() {
  const location = useLocation();
  return <output aria-label="مسیر جاری">{location.pathname + location.search}</output>;
}

function renderLoginFlow() {
  return render(
    <AuthProvider>
      <MemoryRouter initialEntries={['/checkout']}>
        <Routes>
          <Route path="/checkout" element={<><h1>Checkout route</h1><CheckoutStart /></>} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="*" element={<CurrentRoute />} />
        </Routes>
      </MemoryRouter>
    </AuthProvider>
  );
}

describe('LoginPage return destination', () => {
  beforeEach(() => {
    loginMock.mockReset().mockResolvedValue({
      accessToken: 'fake-access', refreshToken: 'fake-refresh', expiresAt: '2099-01-01T00:00:00Z'
    });
    getMeMock.mockReset().mockResolvedValue({
      id: 'user-test', email: 'user@example.test', name: 'Test User', displayName: 'Test User', roles: []
    });
  });

  afterEach(cleanup);

  it('returns to the checkout route after signing in from checkout', async () => {
    renderLoginFlow();

    fireEvent.click(screen.getByRole('link', { name: 'ورود از تسویه‌حساب' }));
    expect(await screen.findByRole('heading', { name: 'ورود به حساب' })).toBeTruthy();

    fireEvent.change(screen.getByLabelText('ایمیل'), { target: { value: 'user@example.test' } });
    fireEvent.change(screen.getByLabelText('رمز عبور'), { target: { value: 'fake-password' } });
    fireEvent.click(screen.getByRole('button', { name: 'ورود' }));

    expect(await screen.findByRole('heading', { name: 'Checkout route' })).toBeTruthy();
    expect(loginMock).toHaveBeenCalledWith({ email: 'user@example.test', password: 'fake-password' });
  });

  it('announces a pending login and shows a separate credential error after it fails', async () => {
    const pendingLogin = deferred<Awaited<ReturnType<typeof login>>>();
    const credentialFailure = new Error('Local credential failure');
    loginMock.mockReturnValueOnce(pendingLogin.promise);
    renderLoginFlow();

    fireEvent.click(screen.getByRole('link', { name: 'ورود از تسویه‌حساب' }));
    await screen.findByRole('heading', { name: 'ورود به حساب' });
    fireEvent.change(screen.getByLabelText('ایمیل'), { target: { value: 'user@example.test' } });
    fireEvent.change(screen.getByLabelText('رمز عبور'), { target: { value: 'fake-password' } });
    fireEvent.click(screen.getByRole('button', { name: 'ورود' }));

    expect(loginMock).toHaveBeenCalledOnce();
    const pendingAnnouncement = await screen.findByRole('status');
    expect(pendingAnnouncement.textContent).toBe('در حال انجام…');
    expect(screen.queryByRole('alert')).toBeNull();

    await act(async () => {
      pendingLogin.reject(credentialFailure);
      await pendingLogin.promise.catch(() => undefined);
    });

    const errorAnnouncement = await screen.findByRole('alert');
    expect(errorAnnouncement.textContent).toBe('Local credential failure');
    expect(screen.queryByRole('status')).toBeNull();
  });

});
