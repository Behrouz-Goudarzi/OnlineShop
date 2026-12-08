import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import { getProduct } from '../../api/resources/catalog/actions/getProduct';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { listStockAvailability } from '../../api/resources/inventory/actions/listStockAvailability';
import { listStockBalances } from '../../api/resources/inventory/actions/listStockBalances';
import { listStockLocations } from '../../api/resources/inventory/actions/listStockLocations';
import { listSuppliers } from '../../api/resources/inventory/actions/listSuppliers';
import type { CatalogProduct, CatalogProductListItem } from '../../api/resources/catalog/types';
import type { StockAvailabilityItem, StockBalanceItem, StockLocationItem, SupplierItem } from '../../api/resources/inventory/types';
import { InventoryPage } from './InventoryPage';

vi.mock('../../api/resources/catalog/actions/getProduct', () => ({ getProduct: vi.fn() }));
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
    expect(listStockBalances).toHaveBeenCalled();
  });

  it('resolves a balance product name when it is outside the first 100 catalog results', async () => {
    const firstPageProducts = Array.from({ length: 100 }, (_, index) => ({
      ...product,
      id: `product-${String(index + 1).padStart(3, '0')}`,
      name: `Product ${String(index + 1).padStart(3, '0')}`
    }));
    const targetProduct: CatalogProduct = {
      ...firstPageProducts[0],
      id: 'product-101',
      name: 'Product 101',
      quantityDiscounts: [], images: [], bundleItems: [], tags: [], relatedProducts: [], priceHistory: [], discountPolicies: []
    };
    vi.mocked(listStockLocations).mockResolvedValue([location]);
    vi.mocked(listSuppliers).mockResolvedValue([supplier]);
    vi.mocked(listProducts).mockResolvedValue({ items: firstPageProducts, totalCount: 101, page: 1, pageSize: 100 });
    vi.mocked(getProduct).mockResolvedValue(targetProduct);
    vi.mocked(listStockBalances).mockResolvedValue([
      { productId: firstPageProducts[0].id, locationId: location.id, quantity: 3 },
      { productId: targetProduct.id, locationId: location.id, quantity: 7 }
    ]);
    vi.mocked(listStockAvailability).mockResolvedValue([
      { productId: firstPageProducts[0].id, onHand: 3, reserved: 0, available: 3 },
      { productId: targetProduct.id, onHand: 7, reserved: 0, available: 7 }
    ]);

    render(<InventoryPage />);

    const panel = screen.getByRole('tabpanel');
    const table = await within(panel).findByRole('table');
    const firstBalanceRow = await within(table).findByRole('row', { name: /Product 001/ });
    expect(within(firstBalanceRow).getAllByRole('cell')[0]).toHaveTextContent('Product 001');
    const targetLabel = await within(table).findByText('Product 101');
    const targetBalanceRow = targetLabel.closest('tr');
    expect(targetBalanceRow).not.toBeNull();
    expect(within(targetBalanceRow as HTMLTableRowElement).getAllByRole('cell')[0]).toHaveTextContent('Product 101');
    expect(getProduct).toHaveBeenCalledWith('product-101', expect.any(AbortSignal));
  });
});
