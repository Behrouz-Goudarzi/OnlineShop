import { act, cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

const api = vi.hoisted(() => ({ getDashboardReport: vi.fn(), getTopProducts: vi.fn(), listOrders: vi.fn() }));

vi.mock('../../auth/AuthProvider', () => ({
  useAuth: () => ({ user: { id: 'admin-1', displayName: 'Dashboard Admin', roles: ['Admin'] } })
}));
vi.mock('../../components/ui/ToastProvider', () => ({ useToast: () => ({ notify: vi.fn() }) }));
vi.mock('../../api/resources/reports/actions/getDashboardReport', () => ({ getDashboardReport: api.getDashboardReport }));
vi.mock('../../api/resources/reports/actions/getTopProducts', () => ({ getTopProducts: api.getTopProducts }));
vi.mock('../../api/resources/orders/actions/listOrders', () => ({ listOrders: api.listOrders }));
vi.mock('../../api/resources/reports/actions/downloadReportCsv', () => ({ downloadDashboardCsv: vi.fn() }));

import { MemoryRouter } from 'react-router-dom';
import { OverviewPage } from './OverviewPage';

describe('OverviewPage independent dashboard sections', () => {
  afterEach(() => {
    cleanup();
    vi.restoreAllMocks();
    vi.clearAllMocks();
  });

  it('shows recent orders when the dashboard report fails but order loading succeeds', async () => {
    api.getDashboardReport.mockRejectedValue(new Error('Dashboard report fixture failed'));
    api.getTopProducts.mockResolvedValue([]);
    api.listOrders.mockResolvedValue({
      items: [{
        id: 'os081A-123456', customerName: 'Customer OS-081-A', createdAt: '2026-12-08T09:00:00Z',
        status: 'Processing', total: 120000, lineCount: 1, shippingFee: 0, currency: 'IRR'
      }],
      page: 1,
      pageSize: 5,
      totalCount: 1
    });

    render(<MemoryRouter><OverviewPage /></MemoryRouter>);

    expect(await screen.findByRole('alert')).toHaveTextContent('Dashboard report fixture failed');
    expect(await screen.findByRole('cell', { name: 'Customer OS-081-A' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'os081A-1' })).toHaveAttribute('href', '/orders');
    expect(screen.getAllByText('…').length).toBeGreaterThan(0);
    expect(api.listOrders).toHaveBeenCalledWith({ page: 1, pageSize: 5 }, expect.any(AbortSignal));
  });

  it('keeps the last successful report time through a failed refresh and advances it with a later success', async () => {
    const first = deferred<ReturnType<typeof dashboardReport>>();
    const failedRefresh = deferred<ReturnType<typeof dashboardReport>>();
    const laterSuccess = deferred<ReturnType<typeof dashboardReport>>();
    const receivedAtA = '2026-12-08T09:00:00.000Z';
    const receivedAtB = '2026-12-08T10:00:00.000Z';
    const receivedAtC = '2026-12-08T11:00:00.000Z';
    const now = vi.spyOn(Date, 'now').mockReturnValue(new Date(receivedAtA).getTime());

    api.getDashboardReport
      .mockReturnValueOnce(first.promise)
      .mockReturnValueOnce(failedRefresh.promise)
      .mockReturnValueOnce(laterSuccess.promise);
    api.getTopProducts.mockResolvedValue([]);
    api.listOrders.mockResolvedValue({
      items: [{
        id: 'os082A-123456', customerName: 'Customer OS-082-A', createdAt: receivedAtA,
        status: 'Processing', total: 120000, lineCount: 1, shippingFee: 0, currency: 'IRR'
      }],
      page: 1,
      pageSize: 5,
      totalCount: 1
    });

    render(<MemoryRouter><OverviewPage /></MemoryRouter>);
    await act(async () => { first.resolve(dashboardReport('report-A')); });

    expect(await screen.findByText('report-A')).toBeInTheDocument();
    expect(screen.getByText(/آخرین دریافت موفق/).querySelector('time')).toHaveAttribute('datetime', receivedAtA);

    now.mockReturnValue(new Date(receivedAtB).getTime());
    await screen.getByRole('button', { name: 'به‌روزرسانی' }).click();
    expect(api.getDashboardReport).toHaveBeenCalledTimes(2);
    expect(screen.getByText('report-A')).toBeInTheDocument();
    expect(screen.getByText(/آخرین دریافت موفق/).querySelector('time')).toHaveAttribute('datetime', receivedAtA);
    await act(async () => { failedRefresh.reject(new Error('Refresh fixture failed')); });

    expect(await screen.findByRole('alert')).toHaveTextContent('به‌روزرسانی گزارش ناموفق بود');
    expect(screen.getByText('report-A')).toBeInTheDocument();
    expect(screen.getByText(/آخرین دریافت موفق/).querySelector('time')).toHaveAttribute('datetime', receivedAtA);
    expect(screen.getByRole('cell', { name: 'Customer OS-082-A' })).toBeInTheDocument();

    now.mockReturnValue(new Date(receivedAtC).getTime());
    await screen.getByRole('button', { name: 'به‌روزرسانی' }).click();
    expect(api.getDashboardReport).toHaveBeenCalledTimes(3);
    await act(async () => { laterSuccess.resolve(dashboardReport('report-C')); });

    expect(await screen.findByText('report-C')).toBeInTheDocument();
    expect(screen.queryByText('report-A')).not.toBeInTheDocument();
    expect(screen.getByText(/آخرین دریافت موفق/).querySelector('time')).toHaveAttribute('datetime', receivedAtC);
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(screen.getByRole('cell', { name: 'Customer OS-082-A' })).toBeInTheDocument();
  });
});

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((resolvePromise, rejectPromise) => {
    resolve = resolvePromise;
    reject = rejectPromise;
  });
  return { promise, resolve, reject };
}

function dashboardReport(note: string) {
  return {
    from: '2026-11-09',
    to: '2026-12-08',
    currency: 'IRR',
    current: {
      revenue: note === 'report-A' ? 1000 : 3000,
      orders: 1,
      paidOrders: 1,
      averageOrderValue: 1000,
      conversionRate: 0.1,
      pendingPayment: 0,
      awaitingShipment: 0,
      refunded: 0,
      canceled: 0
    },
    previous: null,
    generatedAt: '2026-12-08T00:00:00.000Z',
    notes: [note]
  };
}
