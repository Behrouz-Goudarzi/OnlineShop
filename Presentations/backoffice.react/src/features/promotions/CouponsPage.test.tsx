import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { listCoupons } from '../../api/resources/promotions/actions/listCoupons';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { CouponsPage } from './CouponsPage';

vi.mock('../../api/resources/promotions/actions/listCoupons', () => ({ listCoupons: vi.fn() }));

describe('CouponsPage', () => {
  afterEach(() => {
    vi.clearAllMocks();
    vi.unstubAllGlobals();
  });

  it('copies only the coupon code from its RTL row', async () => {
    const user = userEvent.setup();
    const writeText = vi.fn().mockResolvedValue(undefined);
    vi.stubGlobal('navigator', { ...navigator, clipboard: { writeText } });
    vi.mocked(listCoupons).mockResolvedValue({
      items: [{
        id: 'coupon-1', code: 'NOWRUZ-25', kind: 'Percentage', value: 10, minimumSubtotal: 0,
        startsAt: '2026-01-01T00:00:00Z', endsAt: null, globalLimit: 0, perUserLimit: 1,
        usedCount: 0, isExclusive: false, status: 'Active', etag: 'etag-1'
      }],
      page: 1,
      pageSize: 20,
      totalCount: 1
    });

    render(<div dir="rtl"><ToastProvider><CouponsPage /></ToastProvider></div>);

    const code = await screen.findByText('NOWRUZ-25');
    const row = code.closest('tr');
    expect(row).not.toBeNull();
    await user.click(within(row!).getByRole('button', { name: 'کپی کد' }));

    expect(writeText).toHaveBeenCalledTimes(1);
    expect(writeText).toHaveBeenCalledWith('NOWRUZ-25');
    expect(writeText.mock.calls[0][0]).toBe('NOWRUZ-25');
    expect(writeText.mock.calls[0][0]).not.toMatch(/[\s\u200e\u200f\u202a-\u202e\u2066-\u2069]/u);
  });
});
