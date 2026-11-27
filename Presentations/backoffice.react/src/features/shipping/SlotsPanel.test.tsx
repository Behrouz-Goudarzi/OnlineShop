import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { createDeliverySlot } from '../../api/resources/shipping/actions/createDeliverySlot';
import { deleteDeliverySlot } from '../../api/resources/shipping/actions/deleteDeliverySlot';
import { SlotsPanel } from './SlotsPanel';

vi.mock('../../api/resources/shipping/actions/createDeliverySlot', () => ({ createDeliverySlot: vi.fn() }));
vi.mock('../../api/resources/shipping/actions/updateDeliverySlot', () => ({ updateDeliverySlot: vi.fn() }));
vi.mock('../../api/resources/shipping/actions/changeDeliverySlotStatus', () => ({ changeDeliverySlotStatus: vi.fn() }));
vi.mock('../../api/resources/shipping/actions/deleteDeliverySlot', () => ({ deleteDeliverySlot: vi.fn() }));

const zones = [{ id: 'z1', name: 'تهران', code: 'THR', province: 'تهران', city: 'تهران', active: true }];
const methods = [
  { id: 'm1', name: 'پیک تهران', code: 'COURIER', description: null, deliveryType: 1, baseFee: 50000, freeOverAmount: null, estimatedDays: 1, active: true, sortOrder: 0 }
];
const slot = {
  id: 's1',
  name: 'صبح شنبه',
  dayOfWeek: 6,
  startTime: '09:00:00',
  endTime: '12:00:00',
  capacity: 20,
  zoneId: 'z1',
  methodId: 'm1',
  active: true
};

describe('SlotsPanel', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('rejects a slot whose end time is not after the start time', async () => {
    const user = userEvent.setup();
    render(
      <ToastProvider>
        <SlotsPanel slots={[]} zones={zones} methods={methods} onChanged={() => undefined} />
      </ToastProvider>
    );

    await user.click(screen.getByRole('button', { name: 'بازهٔ تازه' }));
    await user.type(screen.getByLabelText('نام بازه'), 'عصر شنبه');
    await user.clear(screen.getByLabelText('ساعت شروع'));
    await user.type(screen.getByLabelText('ساعت شروع'), '15:00');
    await user.clear(screen.getByLabelText('ساعت پایان'));
    await user.type(screen.getByLabelText('ساعت پایان'), '12:00');
    await user.click(screen.getByRole('button', { name: 'ذخیرهٔ بازه' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('ساعت پایان باید بعد از ساعت شروع باشد.');
    expect(createDeliverySlot).not.toHaveBeenCalled();
  });

  it('keeps the slot when the delete confirmation is declined', async () => {
    const user = userEvent.setup();
    vi.spyOn(window, 'confirm').mockReturnValue(false);

    render(
      <ToastProvider>
        <SlotsPanel slots={[slot]} zones={zones} methods={methods} onChanged={() => undefined} />
      </ToastProvider>
    );

    await user.click(screen.getByRole('button', { name: 'حذف صبح شنبه' }));

    await waitFor(() => expect(window.confirm).toHaveBeenCalledWith(expect.stringContaining('صبح شنبه')));
    expect(deleteDeliverySlot).not.toHaveBeenCalled();
  });
});
