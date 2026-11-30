import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';

const api = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }));
vi.mock('../../api/client', () => api);
vi.mock('../../auth/AuthProvider', () => ({
  useAuth: () => ({ user: { id: 'cashier-1', email: 'cashier@example.com', name: 'Cashier', displayName: 'Cashier', roles: ['Cashier'] } })
}));

import { PosPage } from './PosPage';

describe('PosPage', () => {
  beforeEach(() => {
    api.get.mockReset();
    api.post.mockReset();
    api.get.mockImplementation((path: string) => {
      if (path === 'api/pos/terminals') return Promise.resolve([{ id: 'terminal-1', code: 'C1', name: 'صندوق یک', isActive: true }]);
      if (path.startsWith('api/catalog/barcodes/')) return Promise.resolve({
        productId: 'product-1', name: 'نخود', sku: 'SKU-1', barcode: '55123457', salesUnit: 'کیلوگرم',
        pricePerUnit: 150000, minimumQuantity: 100, orderIncrement: 100
      });
      return Promise.resolve(null);
    });
  });

  it('opens a shift for the selected active terminal', async () => {
    const user = userEvent.setup();
    api.post.mockResolvedValue({ id: 'shift-1', terminalId: 'terminal-1', openingCash: 500000 });
    render(<MemoryRouter><PosPage /></MemoryRouter>);

    await user.selectOptions(await screen.findByLabelText('صندوق فروش'), 'terminal-1');
    await user.type(screen.getByLabelText('موجودی نقدی اولیه (ریال)'), '500000');
    await user.click(screen.getByRole('button', { name: 'بازکردن شیفت' }));

    await waitFor(() => expect(api.post).toHaveBeenCalledWith('api/pos/shifts', {
      terminalId: 'terminal-1', openingCash: 500000
    }, { auth: true }));
    expect(await screen.findByText('شیفت باز است')).toBeInTheDocument();
    await user.type(screen.getByLabelText('اسکن یا ورود بارکد'), '55123457{Enter}');
    expect(await screen.findByText(/نخود — SKU-1/)).toBeInTheDocument();
  });
});
