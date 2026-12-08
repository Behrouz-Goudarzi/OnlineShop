import { cleanup, render, screen } from '@testing-library/react';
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
});
