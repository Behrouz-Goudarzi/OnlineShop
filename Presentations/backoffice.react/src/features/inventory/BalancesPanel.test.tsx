import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import { listStockBalances } from '../../api/resources/inventory/actions/listStockBalances';
import { listStockAvailability } from '../../api/resources/inventory/actions/listStockAvailability';
import { BalancesPanel } from './BalancesPanel';
import type { InventoryLookups } from './lookups';

vi.mock('../../api/resources/inventory/actions/listStockBalances', () => ({ listStockBalances: vi.fn() }));
vi.mock('../../api/resources/inventory/actions/listStockAvailability', () => ({ listStockAvailability: vi.fn() }));

const listStockBalancesMock = vi.mocked(listStockBalances);
const listStockAvailabilityMock = vi.mocked(listStockAvailability);

const lookups: InventoryLookups = { locations: [], suppliers: [] };

describe('BalancesPanel', () => {
  it('shows an empty state when the warehouse has no balances', async () => {
    listStockBalancesMock.mockResolvedValue([]);
    listStockAvailabilityMock.mockResolvedValue([]);

    render(<BalancesPanel lookups={lookups} productNames={{}} refreshKey={0} />);

    expect(await screen.findByText('موجودی ثبت نشده است')).toBeInTheDocument();
    expect(listStockAvailabilityMock).not.toHaveBeenCalled();
  });
});
