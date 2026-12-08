import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { getProduct } from '../../api/resources/catalog/actions/getProduct';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { createStockLocation } from '../../api/resources/inventory/actions/createStockLocation';
import { listStockAvailability } from '../../api/resources/inventory/actions/listStockAvailability';
import { listStockBalances } from '../../api/resources/inventory/actions/listStockBalances';
import { listStockLedger } from '../../api/resources/inventory/actions/listStockLedger';
import { listStockLocations } from '../../api/resources/inventory/actions/listStockLocations';
import { listSuppliers } from '../../api/resources/inventory/actions/listSuppliers';
import type { CatalogProduct, CatalogProductListItem } from '../../api/resources/catalog/types';
import type { StockAvailabilityItem, StockBalanceItem, StockLocationItem, SupplierItem } from '../../api/resources/inventory/types';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { InventoryPage } from './InventoryPage';

function CurrentSearch() {
  return <output data-testid="current-search">{useLocation().search}</output>;
}

function renderInventory(initialEntry = '/inventory') {
  return render(
    <ToastProvider>
      <MemoryRouter initialEntries={[initialEntry]}>
        <InventoryPage />
      </MemoryRouter>
    </ToastProvider>
  );
}

vi.mock('../../api/resources/catalog/actions/getProduct', () => ({ getProduct: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/createStockLocation', () => ({ createStockLocation: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/listStockAvailability', () => ({ listStockAvailability: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/listStockBalances', () => ({ listStockBalances: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/listStockLedger', () => ({ listStockLedger: vi.fn() }));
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
    const user = userEvent.setup();
    vi.mocked(listStockLocations).mockResolvedValue([location]);
    vi.mocked(listSuppliers)
      .mockRejectedValueOnce(new Error('فهرست تأمین‌کنندگان آزمایشی بارگیری نشد.'))
      .mockResolvedValueOnce([supplier]);
    vi.mocked(listProducts).mockResolvedValue({ items: [product], totalCount: 1, page: 1, pageSize: 100 });
    vi.mocked(listStockBalances).mockResolvedValue([balance]);
    vi.mocked(listStockAvailability).mockResolvedValue([availability]);

    renderInventory();

    const panel = screen.getByRole('tabpanel');
    const row = await within(panel).findByRole('row', { name: /محصول آزمایشی/ });
    expect(within(row).getByText('مکان آزمایشی')).toBeInTheDocument();
    expect(within(row).getByText('محصول آزمایشی')).toBeInTheDocument();
    expect(within(panel).getByRole('alert')).toHaveTextContent('فهرست تأمین‌کنندگان آزمایشی بارگیری نشد.');
    expect(listStockLocations).toHaveBeenCalledTimes(1);
    expect(listSuppliers).toHaveBeenCalledTimes(1);
    expect(listProducts).toHaveBeenCalledTimes(1);
    expect(listStockBalances).toHaveBeenCalled();

    await user.click(within(panel).getByRole('button', { name: 'تلاش دوباره' }));
    await waitFor(() => expect(listSuppliers).toHaveBeenCalledTimes(2));
    await waitFor(() => expect(within(panel).queryByRole('alert')).not.toBeInTheDocument());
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

    renderInventory();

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

  it('refreshes the visible balance without reloading unchanged lookups', async () => {
    const user = userEvent.setup();
    const initialBalance = { productId: product.id, locationId: location.id, quantity: 4 };
    const refreshedBalance = { ...initialBalance, quantity: 9 };
    vi.mocked(listStockLocations).mockResolvedValue([location]);
    vi.mocked(listSuppliers).mockResolvedValue([supplier]);
    vi.mocked(listProducts).mockResolvedValue({ items: [product], totalCount: 1, page: 1, pageSize: 100 });
    vi.mocked(listStockBalances).mockResolvedValue([initialBalance]);
    vi.mocked(listStockAvailability).mockResolvedValue([availability]);

    renderInventory();
    const panel = screen.getByRole('tabpanel');
    const table = await within(panel).findByRole('table');
    const initialRow = await within(table).findByRole('row', { name: /محصول آزمایشی/ });
    expect(within(initialRow).getAllByRole('cell')[2]).toHaveTextContent(/۴/);

    const before = {
      locations: vi.mocked(listStockLocations).mock.calls.length,
      suppliers: vi.mocked(listSuppliers).mock.calls.length,
      products: vi.mocked(listProducts).mock.calls.length,
      balances: vi.mocked(listStockBalances).mock.calls.length
    };
    vi.mocked(listStockBalances).mockResolvedValue([refreshedBalance]);

    await user.click(screen.getByRole('button', { name: 'به‌روزرسانی' }));
    await waitFor(() => {
      const refreshedRow = within(screen.getByRole('tabpanel')).getByRole('row', { name: /محصول آزمایشی/ });
      expect(within(refreshedRow).getAllByRole('cell')[2]).toHaveTextContent(/۹/);
    });

    const after = {
      locations: vi.mocked(listStockLocations).mock.calls.length,
      suppliers: vi.mocked(listSuppliers).mock.calls.length,
      products: vi.mocked(listProducts).mock.calls.length,
      balances: vi.mocked(listStockBalances).mock.calls.length
    };
    expect(after).toEqual({
      locations: before.locations,
      suppliers: before.suppliers,
      products: before.products,
      balances: before.balances + 1
    });
  });

  it('retries failed reference lookups from the page error', async () => {
    const user = userEvent.setup();
    vi.mocked(listStockLocations)
      .mockRejectedValueOnce(new Error('فهرست مکان‌ها بارگیری نشد.'))
      .mockResolvedValue([location]);
    vi.mocked(listSuppliers).mockResolvedValue([supplier]);
    vi.mocked(listProducts).mockResolvedValue({ items: [product], totalCount: 1, page: 1, pageSize: 100 });
    vi.mocked(listStockBalances).mockResolvedValue([balance]);
    vi.mocked(listStockAvailability).mockResolvedValue([availability]);

    renderInventory();
    expect(await screen.findByText('فهرست مکان‌ها بارگیری نشد.')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'تلاش دوباره' }));

    const row = await within(screen.getByRole('tabpanel')).findByRole('row', { name: /محصول آزمایشی/ });
    expect(within(row).getByText('مکان آزمایشی')).toBeInTheDocument();
    expect(listStockLocations).toHaveBeenCalledTimes(2);
  });

  it('reloads lookups after a stock reference is created in settings', async () => {
    const user = userEvent.setup();
    const newLocation: StockLocationItem = { ...location, id: 'location-2', name: 'مکان تازه' };
    vi.mocked(listStockLocations)
      .mockResolvedValueOnce([location])
      .mockResolvedValue([location, newLocation]);
    vi.mocked(listSuppliers).mockResolvedValue([supplier]);
    vi.mocked(listProducts).mockResolvedValue({ items: [product], totalCount: 1, page: 1, pageSize: 100 });
    vi.mocked(listStockBalances).mockResolvedValue([balance]);
    vi.mocked(listStockAvailability).mockResolvedValue([availability]);
    vi.mocked(createStockLocation).mockResolvedValue({ id: newLocation.id });

    renderInventory();
    await screen.findByRole('tabpanel');
    await user.click(screen.getByRole('tab', { name: 'محل‌ها و تأمین‌کنندگان' }));
    await user.type(screen.getByLabelText('نام محل'), newLocation.name);
    await user.click(screen.getByRole('button', { name: 'ساخت محل' }));

    expect(await screen.findByText(newLocation.name)).toBeInTheDocument();
    expect(createStockLocation).toHaveBeenCalledTimes(1);
    expect(listStockLocations).toHaveBeenCalledTimes(2);
    expect(listSuppliers).toHaveBeenCalledTimes(2);
    expect(listProducts).toHaveBeenCalledTimes(2);
  });

  it('writes the ledger tab to the URL and restores its content from a fresh URL', async () => {
    const user = userEvent.setup();
    vi.mocked(listStockLocations).mockResolvedValue([location]);
    vi.mocked(listSuppliers).mockResolvedValue([supplier]);
    vi.mocked(listProducts).mockResolvedValue({ items: [product], totalCount: 1, page: 1, pageSize: 100 });
    vi.mocked(listStockBalances).mockResolvedValue([balance]);
    vi.mocked(listStockAvailability).mockResolvedValue([availability]);
    vi.mocked(listStockLedger).mockResolvedValue([{
      id: 'ledger-entry-1', productId: product.id, locationId: location.id, quantity: 6,
      kind: 'Adjustment', occurredAt: '2030-01-01T10:00:00Z', reference: 'LOCAL-LEDGER-ENTRY'
    }]);

    const { unmount } = render(
      <ToastProvider>
        <MemoryRouter initialEntries={['/inventory?campaign=summer']}>
          <InventoryPage />
          <CurrentSearch />
        </MemoryRouter>
      </ToastProvider>
    );
    await screen.findByRole('tabpanel');
    expect(screen.getByRole('tab', { name: 'موجودی' })).toHaveAttribute('aria-selected', 'true');
    await user.click(screen.getByRole('tab', { name: 'دفتر انبار' }));
    expect(screen.getByTestId('current-search')).toHaveTextContent('campaign=summer');
    expect(screen.getByTestId('current-search')).toHaveTextContent('tab=ledger');

    unmount();
    render(
      <ToastProvider>
        <MemoryRouter initialEntries={['/inventory?campaign=summer&tab=ledger']}>
          <InventoryPage />
          <CurrentSearch />
        </MemoryRouter>
      </ToastProvider>
    );

    const ledgerTab = screen.getByRole('tab', { name: 'دفتر انبار' });
    expect(ledgerTab).toHaveAttribute('aria-selected', 'true');
    const panel = screen.getByRole('tabpanel');
    const ledgerRow = await within(panel).findByRole('row', { name: /LOCAL-LEDGER-ENTRY/ });
    expect(within(ledgerRow).getByText('مکان آزمایشی')).toBeInTheDocument();
    expect(within(ledgerRow).getByText('محصول آزمایشی')).toBeInTheDocument();
  });

  it.each(['', '?tab=unknown'])('defaults to balances for unsupported tab query %s', async (query) => {
    vi.mocked(listStockLocations).mockResolvedValue([location]);
    vi.mocked(listSuppliers).mockResolvedValue([supplier]);
    vi.mocked(listProducts).mockResolvedValue({ items: [product], totalCount: 1, page: 1, pageSize: 100 });
    vi.mocked(listStockBalances).mockResolvedValue([balance]);
    vi.mocked(listStockAvailability).mockResolvedValue([availability]);

    renderInventory(`/inventory${query}`);

    expect(screen.getByRole('tab', { name: 'موجودی' })).toHaveAttribute('aria-selected', 'true');
    const row = await within(screen.getByRole('tabpanel')).findByRole('row', { name: /محصول آزمایشی/ });
    expect(within(row).getByText('مکان آزمایشی')).toBeInTheDocument();
  });
});
