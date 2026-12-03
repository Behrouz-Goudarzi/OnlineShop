import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { listMyReturns } from '../api/resources/returns/actions/listReturns';
import type { CustomerReturn } from '../api/resources/returns/types';
import { ReturnsPage } from './ReturnsPage';

vi.mock('../api/resources/returns/actions/listReturns', () => ({ listMyReturns: vi.fn() }));

const listMyReturnsMock = vi.mocked(listMyReturns);

const returnItem = (status: CustomerReturn['status'], statusTitle: string): CustomerReturn => ({
  id: 'return-1',
  orderId: 'order-1',
  status,
  statusTitle,
  reason: 'Other',
  reasonTitle: 'سایر',
  destination: 'Wallet',
  currency: 'IRR',
  requestedAt: '2026-11-20T10:00:00Z',
  refundAmount: 42_000,
  shippingRefund: 0,
  totalRefund: 42_000,
  photoUrls: [],
  lines: [],
  ageDays: 13
});

function renderReturns() {
  return render(
    <MemoryRouter>
      <ReturnsPage />
    </MemoryRouter>
  );
}

describe('Storefront ReturnsPage', () => {
  beforeEach(() => {
    listMyReturnsMock.mockResolvedValue({
      items: [returnItem('Refunded', 'بازپرداخت‌شده')],
      page: 1,
      pageSize: 10,
      totalCount: 1
    });
  });

  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('shows historical Refunded status and amount without claiming that money was paid or not paid', async () => {
    renderReturns();

    expect(await screen.findByText(/در سابقهٔ مرجوعی ثبت شده است؛ این وضعیت به‌تنهایی واریز وجه را تأیید نمی‌کند/))
      .toBeTruthy();
    expect(screen.getByText(/مبلغ ثبت‌شدهٔ مرجوعی/)).toBeTruthy();
    expect(screen.queryByText(/مبلغ واریزشده|وجه واریز شد|وجه برنگشته/)).toBeNull();
  });

  it('keeps an ordinary return status and amount label unchanged', async () => {
    listMyReturnsMock.mockResolvedValue({
      items: [returnItem('Inspected', 'بازرسی‌شده')],
      page: 1,
      pageSize: 10,
      totalCount: 1
    });
    renderReturns();

    const returnsList = await screen.findByRole('list');
    expect(returnsList.textContent).toContain('بازرسی‌شده');
    expect(returnsList.textContent).toContain('بازپرداخت');
    expect(screen.queryByText(/واریز وجه را تأیید نمی‌کند/)).toBeNull();
  });
});
