import { describe, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { listPurchaseReceipts } from '../../api/resources/inventory/actions/listPurchaseReceipts';
import { receivePurchaseReceipt } from '../../api/resources/inventory/actions/receivePurchaseReceipt';
import { ReceiptsPanel } from './ReceiptsPanel';
import type { InventoryLookups } from './lookups';

vi.mock('../../api/resources/inventory/actions/listPurchaseReceipts', () => ({ listPurchaseReceipts: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/createPurchaseReceipt', () => ({ createPurchaseReceipt: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/addPurchaseReceiptLine', () => ({ addPurchaseReceiptLine: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/receivePurchaseReceipt', () => ({ receivePurchaseReceipt: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/cancelPurchaseReceipt', () => ({ cancelPurchaseReceipt: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));

const listPurchaseReceiptsMock = vi.mocked(listPurchaseReceipts);
const receivePurchaseReceiptMock = vi.mocked(receivePurchaseReceipt);

const lookups: InventoryLookups = {
  locations: [{ id: 'loc-1', name: 'انبار مرکزی', kind: 'Warehouse', kindTitle: 'انبار', isActive: true }],
  suppliers: [{ id: 'sup-1', name: 'بنکداری نمونه', kind: 'Wholesaler', kindTitle: 'بنکدار', isActive: true }]
};

describe('ReceiptsPanel', () => {
  it('shows the server message when receiving a receipt fails', async () => {
    const user = userEvent.setup();
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    listPurchaseReceiptsMock.mockResolvedValue([{
      id: 'rec-1',
      invoiceNumber: '1404-118',
      supplierId: 'sup-1',
      supplierName: 'بنکداری نمونه',
      locationId: 'loc-1',
      locationName: 'انبار مرکزی',
      status: 'Draft',
      statusTitle: 'پیش‌نویس',
      lineCount: 2,
      total: 500000,
      currency: 'IRR',
      purchasedAt: '2026-11-01T10:00:00Z',
      receivedAt: null
    }]);
    receivePurchaseReceiptMock.mockRejectedValue(new Error('رسید پیش‌نویس معتبر نیست.'));

    render(
      <ToastProvider>
        <ReceiptsPanel lookups={lookups} refreshKey={0} onChanged={() => undefined} />
      </ToastProvider>
    );

    await screen.findByText('1404-118');
    await user.click(screen.getByRole('button', { name: 'باز کردن' }));
    const dialog = await screen.findByRole('dialog');
    await user.click(within(dialog).getByRole('button', { name: 'دریافت رسید' }));

    expect(await screen.findByText('رسید پیش‌نویس معتبر نیست.')).toBeInTheDocument();
    expect(receivePurchaseReceiptMock).toHaveBeenCalledWith('rec-1');
  });
});
