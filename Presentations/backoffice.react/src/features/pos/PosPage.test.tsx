import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';

const api = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn(), reportKind: 'X' }));
vi.mock('../../api/client', () => api);
vi.mock('../../auth/AuthProvider', () => ({
  useAuth: () => ({ user: { id: 'cashier-1', email: 'cashier@example.com', name: 'Cashier', displayName: 'Cashier', roles: ['Cashier'] } })
}));

import { PosPage } from './PosPage';

describe('PosPage', () => {
  beforeEach(() => {
    api.get.mockReset();
    api.post.mockReset();
    api.reportKind = 'X';
    api.get.mockImplementation((path: string) => {
      if (path === 'api/pos/terminals') return Promise.resolve([{ id: 'terminal-1', code: 'C1', name: 'صندوق یک', isActive: true }]);
      if (path === 'api/pos/shifts/shift-1/report') return Promise.resolve({ kind: api.reportKind, id: 'shift-1', openingCash: 500000,
        expectedCash: 650000, closingCash: api.reportKind === 'Z' ? 650000 : null, cashDifference: api.reportKind === 'Z' ? 0 : null,
        openedAt: '2026-11-30T00:00:00Z', closedAt: api.reportKind === 'Z' ? '2026-11-30T01:00:00Z' : null,
        saleCount: 1, salesTotal: 150000, latestReceiptNumber: 1, payments: [{ method: 'Cash', total: 150000, count: 1 }] });
      if (path.startsWith('api/catalog/barcodes/')) return Promise.resolve({
        productId: 'product-1', name: 'نخود', sku: 'SKU-1', barcode: '55123457', salesUnit: 'کیلوگرم',
        pricePerUnit: 150000, minimumQuantity: 1, orderIncrement: 1
      });
      return Promise.resolve(null);
    });
  });

  it('opens a shift for the selected active terminal', async () => {
    const user = userEvent.setup();
    api.post.mockImplementation((path: string) => {
      if (path === 'api/pos/shifts') return Promise.resolve({ id: 'shift-1', terminalId: 'terminal-1', openingCash: 500000, expectedCash: 500000 });
      if (path === 'api/pos/sales/quote') return Promise.resolve({ total: 150000, currency: 'IRR', lines: [{
        productId: 'product-1', name: 'نخود', unitPrice: 150000, quantity: 1, gross: 150000, discount: 0, tax: 0, net: 150000
      }] });
      if (path === 'api/pos/sales') return Promise.resolve({ id: 'sale-1', receiptNumber: 1, total: 150000,
        createdAt: '2026-11-30T00:00:00Z', lines: [], payments: [{ method: 'Cash', amount: 150000 }] });
      if (path === 'api/pos/shifts/shift-1/close') return Promise.resolve({ id: 'shift-1', cashDifference: 0 });
      return Promise.reject(new Error('unexpected endpoint'));
    });
    render(<MemoryRouter><PosPage /></MemoryRouter>);

    await user.selectOptions(await screen.findByLabelText('صندوق فروش'), 'terminal-1');
    await user.type(screen.getByLabelText('موجودی نقدی اولیه (ریال)'), '500000');
    await user.click(screen.getByRole('button', { name: 'بازکردن شیفت' }));

    await waitFor(() => expect(api.post).toHaveBeenCalledWith('api/pos/shifts', {
      terminalId: 'terminal-1', openingCash: 500000
    }, { auth: true }));
    expect(await screen.findByText(/باز/)).toBeInTheDocument();
    await user.type(screen.getByLabelText(/بارکد کالا/), '55123457{Enter}');
    expect(await screen.findByText(/نخود/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'افزودن به سبد' }));
    await waitFor(() => expect(screen.getByRole('button', { name: /ثبت فروش/ })).toBeEnabled());
    await user.click(screen.getByRole('button', { name: /ثبت فروش/ }));
    await waitFor(() => expect(api.post).toHaveBeenCalledWith('api/pos/sales', {
      shiftId: 'shift-1', lines: [{ productId: 'product-1', quantity: 1 }], payments: [{ method: 'Cash', amount: 150000 }]
    }, expect.objectContaining({ auth: true, idempotencyKey: expect.any(String) })));
    expect(await screen.findByText(/فروش با رسید/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: /گزارش میان‌شیفت X/ }));
    expect(await screen.findByText('گزارش X صندوق')).toBeInTheDocument();
    expect(api.get).toHaveBeenCalledWith('api/pos/shifts/shift-1/report', { auth: true });
    await user.type(screen.getByLabelText('وجه نقد شمارش‌شده'), '650000');
    api.reportKind = 'Z';
    await user.click(screen.getByRole('button', { name: 'بستن شیفت' }));
    expect(await screen.findByText('گزارش Z صندوق')).toBeInTheDocument();
  });
});
