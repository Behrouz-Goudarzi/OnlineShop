import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { getDashboardReport } from '../../api/resources/reports/actions/getDashboardReport';
import { AdminLayout } from './AdminLayout';

const mocks = vi.hoisted(() => ({
  auth: {
    user: { id: 'operator-1', displayName: 'اپراتور', email: 'operator@example.test', roles: ['Admin'] as string[] },
    logout: vi.fn(),
    impersonating: false,
    endImpersonation: vi.fn()
  },
  preference: { value: 'light' as 'light' | 'dark' | 'system' },
  setPreference: vi.fn(),
  notify: vi.fn(),
  getDashboardReport: vi.fn()
}));

vi.mock('../../auth/AuthProvider', () => ({ useAuth: () => mocks.auth }));
vi.mock('../../lib/theme', () => ({ useTheme: () => ({ preference: mocks.preference.value, setPreference: mocks.setPreference }) }));
vi.mock('../../components/ui/ToastProvider', () => ({ useToast: () => ({ notify: mocks.notify }) }));
vi.mock('../../api/resources/reports/actions/getDashboardReport', () => ({ getDashboardReport: mocks.getDashboardReport }));

const report = {
  from: '2026-12-01',
  to: '2026-12-04',
  currency: 'IRR',
  current: {
    revenue: 100,
    orders: 2,
    paidOrders: 1,
    averageOrderValue: 100,
    conversionRate: 50,
    pendingPayment: 3,
    awaitingShipment: 4,
    refunded: 0,
    canceled: 0
  },
  previous: null,
  generatedAt: '2026-12-04T00:00:00Z',
  notes: []
};

function setViewportMobile(mobile: boolean) {
  vi.stubGlobal('matchMedia', vi.fn().mockImplementation((query: string) => ({
    matches: mobile && query === '(max-width: 900px)',
    media: query,
    onchange: null,
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
    addListener: vi.fn(),
    removeListener: vi.fn(),
    dispatchEvent: vi.fn()
  })));
}

function renderLayout(path = '/', mobile = true) {
  setViewportMobile(mobile);
  return render(
    <MemoryRouter initialEntries={[path]}>
      <Routes>
        <Route element={<AdminLayout />}>
          <Route path="*" element={<p>محتوای آزمایشی</p>} />
        </Route>
      </Routes>
    </MemoryRouter>
  );
}

describe('AdminLayout mobile navigation and action-center access', () => {
  beforeEach(() => {
    mocks.auth.user = { id: 'operator-1', displayName: 'اپراتور', email: 'operator@example.test', roles: ['Admin'] };
    mocks.auth.impersonating = false;
    mocks.getDashboardReport.mockResolvedValue(report);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    vi.clearAllMocks();
  });

  it('opens the real navigation links on mobile, closes with Escape, and returns focus to the opener', async () => {
    const user = userEvent.setup();
    renderLayout();
    const opener = screen.getByRole('button', { name: 'باز کردن ناوبری' });
    const sidebar = document.querySelector('aside[aria-label="ناوبری پنل"]');
    expect(sidebar).toHaveAttribute('inert');

    await user.click(opener);
    expect(opener).toHaveAttribute('aria-expanded', 'true');
    expect(document.querySelector('aside[aria-label="ناوبری پنل"] button[aria-label="بستن ناوبری"]')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'سفارش‌ها' })).toBeInTheDocument();

    await user.keyboard('{Escape}');
    expect(opener).toHaveAttribute('aria-expanded', 'false');
    expect(opener).toHaveFocus();
    expect(sidebar).toHaveAttribute('inert');
  });

  it('keeps the menu link clickable after opening it on mobile', async () => {
    const user = userEvent.setup();
    renderLayout();
    const opener = screen.getByRole('button', { name: 'باز کردن ناوبری' });
    await user.click(opener);
    await user.click(screen.getByRole('link', { name: 'سفارش‌ها' }));

    expect(await screen.findByText('محتوای آزمایشی')).toBeInTheDocument();
    expect(opener).toHaveAttribute('aria-expanded', 'false');
    expect(opener).toHaveFocus();
  });

  it('keeps the desktop sidebar interactive when mobile navigation is closed', () => {
    renderLayout('/', false);
    const sidebar = document.querySelector('aside[aria-label="ناوبری پنل"]');
    expect(sidebar).not.toHaveAttribute('inert');
    expect(screen.getByRole('link', { name: 'سفارش‌ها' })).toBeInTheDocument();
  });

  it('shows action-center data after a successful report read for an administrator', async () => {
    const user = userEvent.setup();
    renderLayout();
    await waitFor(() => expect(getDashboardReport).toHaveBeenCalledTimes(1));
    await user.click(screen.getByRole('button', { name: /مرکز اقدام‌ها/ }));

    expect(await screen.findByRole('dialog', { name: 'مرکز اقدام‌ها' })).toBeInTheDocument();
    expect(await screen.findByText('آمادهٔ ارسال')).toBeInTheDocument();
  });

  it('shows a retry after the first report-read failure and retries only the report GET', async () => {
    const user = userEvent.setup();
    mocks.getDashboardReport.mockRejectedValueOnce(new Error('گزارش در دسترس نیست')).mockResolvedValueOnce(report);
    renderLayout();
    await waitFor(() => expect(getDashboardReport).toHaveBeenCalledTimes(1));
    await user.click(screen.getByRole('button', { name: /مرکز اقدام‌ها/ }));
    expect(await screen.findByRole('alert')).toHaveTextContent('گزارش در دسترس نیست');

    await user.click(screen.getByRole('button', { name: 'تلاش دوباره' }));
    expect(await screen.findByText('آمادهٔ ارسال')).toBeInTheDocument();
    expect(getDashboardReport).toHaveBeenCalledTimes(2);
  });

  it.each(['Cashier', 'Warehouse'])('does not fetch or expose action-center commands to %s', async (role) => {
    const user = userEvent.setup();
    mocks.auth.user = { id: 'operator-1', displayName: 'اپراتور', email: 'operator@example.test', roles: [role] };
    renderLayout();
    expect(screen.queryByRole('button', { name: /مرکز اقدام‌ها/ })).not.toBeInTheDocument();
    expect(getDashboardReport).not.toHaveBeenCalled();

    await user.click(screen.getByRole('button', { name: 'جستجوی سریع' }));
    await user.type(screen.getByRole('combobox'), 'مرکز اقدام‌ها');
    expect(screen.queryByRole('button', { name: 'مرکز اقدام‌ها' })).not.toBeInTheDocument();
    expect(getDashboardReport).not.toHaveBeenCalled();
  });

  it('does not read or expose action-center data while impersonating', () => {
    mocks.auth.impersonating = true;
    renderLayout();
    expect(screen.queryByRole('button', { name: /مرکز اقدام‌ها/ })).not.toBeInTheDocument();
    expect(getDashboardReport).not.toHaveBeenCalled();
  });
});
