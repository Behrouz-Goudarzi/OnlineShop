import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { listStockAvailability } from '../../api/resources/inventory/actions/listStockAvailability';
import { listStockBalances } from '../../api/resources/inventory/actions/listStockBalances';
import { listStockLocations } from '../../api/resources/inventory/actions/listStockLocations';
import { listSuppliers } from '../../api/resources/inventory/actions/listSuppliers';
import type { CatalogProductListItem } from '../../api/resources/catalog/types';
import type { StockAvailabilityItem, StockBalanceItem, StockLocationItem, SupplierItem } from '../../api/resources/inventory/types';
import { InventoryPage } from './InventoryPage';

vi.mock('../../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/listStockAvailability', () => ({ listStockAvailability: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/listStockBalances', () => ({ listStockBalances: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/listStockLocations', () => ({ listStockLocations: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/listSuppliers', () => ({ listSuppliers: vi.fn() }));

const location: StockLocationItem = { id: 'location-1', name: 'مکان آزمایشی', kind: 'Warehouse', kindTitle: 'انبار', isActive: true };
const supplier: SupplierItem = { id: 'supplier-1', name: 'تأمین‌کننده آزمایشی', kind: 'General', kindTitle: 'عمومی', isActive: true };
const product: CatalogProductListItem = {
  id: 'product-1', name: 'محصول آزمایشی', categoryId: 'category-1', unit: 'Piece', price: 1000,
  currency: 'IRR', imageUrl: '', description: '', available: true, salesUnit: 'Piece', salesUnitTitle: 'عدد',
  pricePerUnit: 1000, minimumOrderQuantity: 1, orderIncrement: 1, status: 'Draft', statusTitle: 'پیش‌نویس', stockQuantity: 7
};
const balance: StockBalanceItem = { productId: product.id, locationId: location.id, quantity: 7 };
const availability: StockAvailabilityItem = { productId: product.id, onHand: 7, reserved: 2, available: 5 };

describe('InventoryPage', () => {
  afterEach(() => vi.clearAllMocks());

  it('keeps balances visible when supplier lookup fails', async () => {
    vi.mocked(listStockLocations).mockResolvedValue([location]);
    vi.mocked(listSuppliers).mockRejectedValue(new Error('فهرست تأمین‌کنندگان آزمایشی بارگیری نشد.'));
    vi.mocked(listProducts).mockResolvedValue({ items: [product], totalCount: 1, page: 1, pageSize: 100 });
    vi.mocked(listStockBalances).mockResolvedValue([balance]);
    vi.mocked(listStockAvailability).mockResolvedValue([availability]);

    render(<InventoryPage />);

    const panel = screen.getByRole('tabpanel');
    const row = await within(panel).findByRole('row', { name: /محصول آزمایشی/ });
    expect(within(row).getByText('مکان آزمایشی')).toBeInTheDocument();
    expect(within(row).getByText('محصول آزمایشی')).toBeInTheDocument();
    expect(within(panel).getByRole('alert')).toHaveTextContent('فهرست تأمین‌کنندگان آزمایشی بارگیری نشد.');
    expect(listStockLocations).toHaveBeenCalledTimes(1);
    expect(listSuppliers).toHaveBeenCalledTimes(1);
    expect(listProducts).toHaveBeenCalledTimes(1);
    expect(listStockBalances).toHaveBeenCalledTimes(1);
  });
});
