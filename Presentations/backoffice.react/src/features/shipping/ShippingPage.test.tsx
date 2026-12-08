import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { listShippingMethods } from '../../api/resources/shipping/actions/listShippingMethods';
import { listShippingZones } from '../../api/resources/shipping/actions/listShippingZones';
import { listDeliverySlots } from '../../api/resources/shipping/actions/listDeliverySlots';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { ShippingPage } from './ShippingPage';

vi.mock('../../api/resources/shipping/actions/listShippingMethods', () => ({ listShippingMethods: vi.fn() }));
vi.mock('../../api/resources/shipping/actions/listShippingZones', () => ({ listShippingZones: vi.fn() }));
vi.mock('../../api/resources/shipping/actions/listDeliverySlots', () => ({ listDeliverySlots: vi.fn() }));

describe('ShippingPage delivery slots', () => {
  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('shows an explicit empty state when loading delivery slots succeeds with no rows', async () => {
    const user = userEvent.setup();
    vi.mocked(listShippingMethods).mockResolvedValue([]);
    vi.mocked(listShippingZones).mockResolvedValue([]);
    vi.mocked(listDeliverySlots).mockResolvedValue([]);

    render(<ToastProvider><ShippingPage /></ToastProvider>);
    await user.click(screen.getByRole('tab', { name: 'بازه‌های تحویل' }));

    expect(await screen.findByText('بازه‌ای ثبت نشده است')).toBeVisible();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(listShippingMethods).toHaveBeenCalledTimes(1);
    expect(listShippingZones).toHaveBeenCalledTimes(1);
    expect(listDeliverySlots).toHaveBeenCalledTimes(1);
  });

  it('shows a loading error instead of the empty state when delivery slot lookup fails', async () => {
    const user = userEvent.setup();
    vi.mocked(listShippingMethods).mockResolvedValue([]);
    vi.mocked(listShippingZones).mockResolvedValue([]);
    vi.mocked(listDeliverySlots).mockRejectedValue(new Error('بارگذاری بازه‌های آزمایشی ناموفق بود.'));

    render(<ToastProvider><ShippingPage /></ToastProvider>);
    await user.click(screen.getByRole('tab', { name: 'بازه‌های تحویل' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('بارگذاری بازه‌های آزمایشی ناموفق بود.');
    expect(screen.queryByText('بازه‌ای ثبت نشده است')).not.toBeInTheDocument();
    expect(listShippingMethods).toHaveBeenCalledTimes(1);
    expect(listShippingZones).toHaveBeenCalledTimes(1);
    expect(listDeliverySlots).toHaveBeenCalledTimes(1);
  });
});
