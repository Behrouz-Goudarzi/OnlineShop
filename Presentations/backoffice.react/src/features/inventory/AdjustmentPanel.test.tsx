import { describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { adjustStock } from '../../api/resources/inventory/actions/adjustStock';
import { listStockLedger } from '../../api/resources/inventory/actions/listStockLedger';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { AdjustmentPanel } from './AdjustmentPanel';
import type { InventoryLookups } from './lookups';

vi.mock('../../api/resources/inventory/actions/adjustStock', () => ({ adjustStock: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/listStockLedger', () => ({ listStockLedger: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));

const adjustStockMock = vi.mocked(adjustStock);
const listStockLedgerMock = vi.mocked(listStockLedger);
const listProductsMock = vi.mocked(listProducts);

const lookups: InventoryLookups = {
  locations: [{ id: 'loc-1', name: 'انبار مرکزی', kind: 'Warehouse', kindTitle: 'انبار', isActive: true }],
  suppliers: []
};

function renderPanel() {
  return render(
    <ToastProvider>
      <AdjustmentPanel
        lookups={lookups}
        productNames={{ 'prod-1': 'زعفران' }}
        refreshKey={0}
        onChanged={() => undefined}
      />
    </ToastProvider>
  );
}

describe('AdjustmentPanel', () => {
  it('rejects a zero quantity before calling the API', async () => {
    const user = userEvent.setup();
    listStockLedgerMock.mockResolvedValue([]);
    listProductsMock.mockResolvedValue({
      items: [{
        id: 'prod-1', name: 'زعفران', categoryId: 'c1', unit: 'Gram', price: 1000, currency: 'TOM',
        imageUrl: '', description: '', available: true, salesUnit: 'Gram', salesUnitTitle: 'گرم',
        pricePerUnit: 1000, minimumOrderQuantity: 1, orderIncrement: 1, status: 'Published',
        statusTitle: 'منتشرشده', stockQuantity: 10
      }],
      page: 1, pageSize: 50, totalCount: 1
    });

    renderPanel();
    await waitFor(() => expect(screen.getByRole('option', { name: /زعفران/ })).toBeInTheDocument());

    await user.type(screen.getByLabelText('مقدار (مثبت یا منفی)'), '0');
    await user.type(screen.getByLabelText('دلیل'), 'شمارش انبار');
    await user.click(screen.getByRole('button', { name: 'ثبت اصلاح' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('مقدار اصلاح باید عددی غیر از صفر باشد');
    expect(adjustStockMock).not.toHaveBeenCalled();
  });

  it('sends a negative quantity after confirmation', async () => {
    const user = userEvent.setup();
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    listStockLedgerMock.mockResolvedValue([]);
    listProductsMock.mockResolvedValue({
      items: [{
        id: 'prod-1', name: 'زعفران', categoryId: 'c1', unit: 'Gram', price: 1000, currency: 'TOM',
        imageUrl: '', description: '', available: true, salesUnit: 'Gram', salesUnitTitle: 'گرم',
        pricePerUnit: 1000, minimumOrderQuantity: 1, orderIncrement: 1, status: 'Published',
        statusTitle: 'منتشرشده', stockQuantity: 10
      }],
      page: 1, pageSize: 50, totalCount: 1
    });
    adjustStockMock.mockResolvedValue(undefined);

    renderPanel();
    await waitFor(() => expect(screen.getByRole('option', { name: /زعفران/ })).toBeInTheDocument());

    await user.type(screen.getByLabelText('مقدار (مثبت یا منفی)'), '-500');
    await user.type(screen.getByLabelText('دلیل'), 'کسر انبار');
    await user.click(screen.getByRole('button', { name: 'ثبت اصلاح' }));

    await waitFor(() => expect(adjustStockMock).toHaveBeenCalledWith({
      productId: 'prod-1',
      locationId: 'loc-1',
      quantity: -500,
      reason: 'کسر انبار'
    }));
  });
});
